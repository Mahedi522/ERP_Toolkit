using ERP_Toolkit.Application.Features.ErpModules.Commands;
using ERP_Toolkit.Application.Features.ErpModules.Queries;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Toolkit.Controllers;

[ApiController]
[Route("api/[controller]")]
// The controller is THIN — no business logic here at all.
// It only does 3 things: receive HTTP request, send to MediatR, return HTTP response.
// If tomorrow you replace REST with gRPC, you only rewrite this file.
public class ErpModulesController : ControllerBase
{
    private readonly IMediator _mediator;

    // IMediator is injected — the controller doesn't know any handler exists.
    // It just sends a message and waits for a response.
    public ErpModulesController(IMediator mediator) => _mediator = mediator;

    // GET api/erpmodules
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await _mediator.Send(new GetAllErpModulesQuery(), ct);
        return Ok(result); // 200 with list
    }

    // GET api/erpmodules/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetErpModuleByIdQuery(id), ct);
        return result is null ? NotFound() : Ok(result); // 404 or 200
    }

    // POST api/erpmodules
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateErpModuleCommand command, CancellationToken ct)
    {
        var created = await _mediator.Send(command, ct);
        // 201 Created — includes Location header pointing to the new resource
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    // PUT api/erpmodules/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateErpModuleCommand command, CancellationToken ct)
    {
        // Make sure route id matches body id
        if (id != command.Id) return BadRequest("ID mismatch.");

        var success = await _mediator.Send(command, ct);
        return success ? NoContent() : NotFound(); // 204 or 404
    }

    // DELETE api/erpmodules/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var success = await _mediator.Send(new DeleteErpModuleCommand(id), ct);
        return success ? NoContent() : NotFound(); // 204 or 404
    }
}