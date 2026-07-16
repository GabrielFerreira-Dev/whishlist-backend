using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers(options =>
{
    // Autenticado por padrão; endpoints públicos usam [AllowAnonymous] explicitamente.
    options.Filters.Add(new AuthorizeFilter());
    options.Filters.Add<WishlistOwnerAuthorizationFilter>();
});
builder.Services.AddHttpContextAccessor();

// O JWT é emitido pelo Knowletter.Auth.Api; aqui só validamos com a mesma chave/issuer/audience —
// nenhuma chamada HTTP entre os dois serviços.
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()
    ?? throw new InvalidOperationException("JwtSettings configuration section is missing.");
var key = System.Text.Encoding.ASCII.GetBytes(jwtSettings.SecretKey);

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new()
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

// Infrastructure
builder.Services.AddCoreMongoPersistence(builder.Configuration);

// Application
builder.Services.AddScoped<CreateWishlistCommandHandler>();
builder.Services.AddScoped<RenameWishlistCommandHandler>();
builder.Services.AddScoped<DeleteWishlistCommandHandler>();
builder.Services.AddScoped<AddItemCommandHandler>();
builder.Services.AddScoped<UpdateItemCommandHandler>();
builder.Services.AddScoped<RemoveItemCommandHandler>();
builder.Services.AddScoped<CreatePersonCommandHandler>();
builder.Services.AddScoped<UpdatePersonCommandHandler>();
builder.Services.AddScoped<DeletePersonCommandHandler>();
builder.Services.AddScoped<GetWishlistQueryHandler>();
builder.Services.AddScoped<GetOwnerWishlistsQueryHandler>();
builder.Services.AddScoped<GetItemQueryHandler>();
builder.Services.AddScoped<GetPersonQueryHandler>();
builder.Services.AddScoped<GetAllPersonsQueryHandler>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseUnhandledExceptionSafetyNet();
app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
