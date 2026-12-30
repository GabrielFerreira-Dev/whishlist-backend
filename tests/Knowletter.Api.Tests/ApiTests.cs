using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Knowletter.Application.Common;
using Knowletter.Application.Events;
using Knowletter.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Knowletter.Api.Tests;

// Precisa de um PostgreSQL de verdade (docker compose up -d).
public sealed class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiTests(WebApplicationFactory<Program> factory) =>
        _factory = factory.WithWebHostBuilder(b => b.UseSetting("environment", "Development"));

    [Fact]
    public async Task Full_flow_from_registration_to_contribution()
    {
        var owner = await OwnerAsync();
        var (eventId, shareToken, categoryId, optionId) = await CreateListAsync(owner);
        var visitor = _factory.CreateClient();

        var receipt = await JsonAsync(await visitor.PostAsJsonAsync(
            $"/api/public/events/{shareToken}/categories/{categoryId}/contributions",
            new { name = "Bia", message = "Parabéns!", amount = 210 }));
        Assert.Equal("chave@pix", receipt.GetProperty("pixKey").GetString());
        Assert.Equal(30, receipt.GetProperty("event").GetProperty("progressPercent").GetInt32());

        var publicText = await visitor.GetStringAsync($"/api/public/events/{shareToken}");
        Assert.DoesNotContain("Bia", publicText);
        Assert.DoesNotContain("chave@pix", publicText);

        await JsonAsync(await visitor.PostAsJsonAsync(
            $"/api/public/events/{shareToken}/categories/{categoryId}/purchases",
            new { optionId, name = "Caio" }));

        var managed = await owner.GetFromJsonAsync<JsonElement>($"/api/events/{eventId}");
        var category = managed.GetProperty("categories")[0];
        Assert.Equal("Purchased", category.GetProperty("status").GetString());
        Assert.Equal(2, category.GetProperty("contributions").GetArrayLength());

        var other = await OwnerAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/events/{eventId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync($"/api/events/{eventId}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/events/{eventId}")).StatusCode);
    }

    [Fact]
    public async Task Simultaneous_contributions_cannot_both_be_saved()
    {
        var owner = await OwnerAsync();
        var (_, shareToken, categoryId, _) = await CreateListAsync(owner);

        using var first = _factory.Services.CreateScope();
        using var second = _factory.Services.CreateScope();
        var firstDb = first.ServiceProvider.GetRequiredService<AppDbContext>();
        var secondDb = second.ServiceProvider.GetRequiredService<AppDbContext>();

        var a = await new EventRepository(firstDb).GetByShareTokenAsync(shareToken);
        var b = await new EventRepository(secondDb).GetByShareTokenAsync(shareToken);
        a!.GetCategory(categoryId).ContributeMoney("A", null, 700, DateTime.UtcNow);
        b!.GetCategory(categoryId).ContributeMoney("B", null, 700, DateTime.UtcNow);

        await firstDb.SaveChangesAsync();
        await Assert.ThrowsAsync<ConcurrencyException>(() => secondDb.SaveChangesAsync());
    }

    private async Task<HttpClient> OwnerAsync()
    {
        var client = _factory.CreateClient();
        var session = await JsonAsync(await client.PostAsJsonAsync("/api/auth/register",
            new { name = "Ana", email = $"{Guid.NewGuid():N}@example.com", password = "senha1234" }));
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());

        // Exercita a rotação do refresh token contra o banco.
        await JsonAsync(await client.PostAsJsonAsync("/api/auth/refresh",
            new { refreshToken = session.GetProperty("refreshToken").GetString() }));
        return client;
    }

    private static async Task<(Guid EventId, string ShareToken, Guid CategoryId, Guid OptionId)> CreateListAsync(HttpClient owner)
    {
        var created = await JsonAsync(await owner.PostAsJsonAsync("/api/events",
            new { name = "Casamento", date = "2027-05-01", pixKey = "chave@pix" }));
        var eventId = created.GetProperty("id").GetGuid();

        var withCategory = await JsonAsync(await owner.PostAsJsonAsync($"/api/events/{eventId}/categories", new { name = "Micro-ondas" }));
        var categoryId = withCategory.GetProperty("categories")[0].GetProperty("id").GetGuid();

        var withOption = await JsonAsync(await owner.PostAsJsonAsync($"/api/events/{eventId}/categories/{categoryId}/options",
            new { title = "Micro-ondas 20L", url = "https://loja.com/p", price = 700, shipping = 0 }));
        var optionId = withOption.GetProperty("categories")[0].GetProperty("options")[0].GetProperty("id").GetGuid();

        return (eventId, created.GetProperty("shareToken").GetString()!, categoryId, optionId);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }
}
