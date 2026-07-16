using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class PersonController : ControllerBase
{
    private readonly CreatePersonCommandHandler _createHandler;
    private readonly UpdatePersonCommandHandler _updateHandler;
    private readonly DeletePersonCommandHandler _deleteHandler;
    private readonly GetPersonQueryHandler _getHandler;
    private readonly GetAllPersonsQueryHandler _getAllHandler;

    public PersonController(
        CreatePersonCommandHandler createHandler,
        UpdatePersonCommandHandler updateHandler,
        DeletePersonCommandHandler deleteHandler,
        GetPersonQueryHandler getHandler,
        GetAllPersonsQueryHandler getAllHandler)
    {
        _createHandler = createHandler;
        _updateHandler = updateHandler;
        _deleteHandler = deleteHandler;
        _getHandler = getHandler;
        _getAllHandler = getAllHandler;
    }

    [HttpPost]
    public async Task<ActionResult<PersonResponse>> CreatePerson([FromBody] CreatePersonRequest request)
    {
        var result = await _createHandler.HandleAsync(new CreatePersonCommand(request.Name, request.Email, request.PhoneNumber));
        if (result.IsFailure) return result.ToProblem(this);
        return CreatedAtAction(nameof(GetPerson), new { id = result.Value.Id }, PersonResponse.From(result.Value));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PersonResponse>> GetPerson(Guid id)
    {
        var result = await _getHandler.HandleAsync(new GetPersonQuery(id));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(PersonResponse.From(result.Value));
    }

    [HttpGet]
    public async Task<ActionResult<List<PersonResponse>>> GetAllPersons()
    {
        var result = await _getAllHandler.HandleAsync(new GetAllPersonsQuery());
        return Ok(result.Value.Select(PersonResponse.From).ToList());
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<PersonResponse>> UpdatePerson(Guid id, [FromBody] UpdatePersonRequest request)
    {
        var result = await _updateHandler.HandleAsync(new UpdatePersonCommand(id, request.Name, request.Email, request.PhoneNumber));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(PersonResponse.From(result.Value));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePerson(Guid id)
    {
        var result = await _deleteHandler.HandleAsync(new DeletePersonCommand(id));
        return result.ToActionResult(this);
    }
}
