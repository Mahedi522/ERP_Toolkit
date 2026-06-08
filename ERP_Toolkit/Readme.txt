ERP_Toolkit.API/
├── Controllers/       ← Your HTTP endpoints
├── Middleware/        ← Error handling, logging
├── Program.cs         ← App startup and DI wiring
└── appsettings.json   ← Connection string to ERP database


bashdotnet new classlib -n ERP_Toolkit.Application
What this does: Creates a new folder called ERP_Toolkit.Application with a .csproj file inside it. 
A Class Library is just a collection of C# classes — it has no web server, no HTTP pipeline, no entry point. 
This is correct because the Application layer is pure business logic that doesn't care about HTTP.

bashdotnet new classlib -n ERP_Toolkit.Domain
What this does: Same as above. Creates your Domain layer — 
the innermost layer that will hold your ERP entities (tables, value objects, business rules). 
This project will have zero references to any other project in your solution.

bashdotnet new classlib -n ERP_Toolkit.Infrastructure
What this does: Creates your Infrastructure layer. This is where Entity Framework Core, your DbContext, 
repository implementations, and any direct database connections to your existing ERP database will live.


Let me build this step by step, with full explanation of every line. This will be a complete CRUD for an ERP Module (like managing ERP modules/departments).

The flow we're building
Before any code — understand this flow. Every request travels through all 4 layers:
HTTP Request
→ Controller (API layer)
→ MediatR Command/Query (Application layer)
→ Repository Interface (Domain layer)
→ Repository Implementation + EF Core (Infrastructure layer)
→ SQL Server (your ERP database)
→ back up the same chain as a response

STEP 1 — Domain Layer (ERP_Toolkit.Domain)
This is the foundation. Write this first, always. No EF Core, no HTTP, nothing external.
1A — Create the Entity
Create folder Entities → new file ErpModule.cs:
csharpnamespace ERP_Toolkit.Domain.Entities;

// This class represents a table row in your ERP database.
// It is a plain C# class — no EF Core attributes, no HTTP concerns.
// Private setters enforce that nobody can randomly change values from outside.
// All changes go through methods defined right here — this is called "encapsulation".

public class ErpModule
{
    public int Id { get; private set; }
    public string ModuleName { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Private constructor — nobody can do "new ErpModule()" from outside.
    // Forces use of the static Create() factory method below.
    private ErpModule() { }

    // Factory method: the only way to create a new ErpModule.
    // Validates data before the object even exists.
    public static ErpModule Create(string moduleName, string description)
    {
        if (string.IsNullOrWhiteSpace(moduleName))
            throw new ArgumentException("Module name is required.");

        return new ErpModule
        {
            ModuleName = moduleName,
            Description = description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    // Update method: the only way to change an existing ErpModule's data.
    // All business rules for updating live here.
    public void Update(string moduleName, string description, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(moduleName))
            throw new ArgumentException("Module name is required.");

        ModuleName = moduleName;
        Description = description;
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }
}
1B — Create the Repository Interface
Create folder Interfaces → new file IErpModuleRepository.cs:
csharpusing ERP_Toolkit.Domain.Entities;

namespace ERP_Toolkit.Domain.Interfaces;

// This interface is a CONTRACT.
// Domain defines WHAT operations are needed.
// Infrastructure decides HOW they are implemented (EF Core, Dapper, raw SQL etc).
// This is called "Dependency Inversion" — the D in SOLID.
// Domain never knows EF Core exists. It just knows "someone will give me these methods."

public interface IErpModuleRepository
{
    // READ — get one by id
    Task<ErpModule?> GetByIdAsync(int id, CancellationToken ct = default);

    // READ — get all
    Task<IReadOnlyList<ErpModule>> GetAllAsync(CancellationToken ct = default);

    // CREATE
    Task<ErpModule> AddAsync(ErpModule module, CancellationToken ct = default);

    // UPDATE — entity is already tracked by EF Core, just save changes
    Task UpdateAsync(ErpModule module, CancellationToken ct = default);

    // DELETE
    Task DeleteAsync(ErpModule module, CancellationToken ct = default);

    // CHECK — useful for validation (does this module name already exist?)
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
}

STEP 2 — Application Layer (ERP_Toolkit.Application)
Install packages first in Package Manager Console:
powershelldotnet add ERP_Toolkit.Application/ERP_Toolkit.Application.csproj package MediatR
dotnet add ERP_Toolkit.Application/ERP_Toolkit.Application.csproj package FluentValidation
dotnet add ERP_Toolkit.Application/ERP_Toolkit.Application.csproj package AutoMapper
2A — Create DTOs
Create folder DTOs → new file ErpModuleDto.cs:
csharpnamespace ERP_Toolkit.Application.DTOs;

// DTO = Data Transfer Object.
// This is what the API returns to the client — NOT the raw Entity.
// Why not return the Entity directly?
//   1. Entities have private setters — JSON serializer can't read them easily.
//   2. You might not want to expose every field (e.g. internal audit fields).
//   3. The shape of your API response should be independent of your database model.

public class ErpModuleDto
{
    public int Id { get; set; }
    public string ModuleName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
2B — Create AutoMapper Profile
Create folder Mappings → new file ErpModuleMappingProfile.cs:
csharpusing AutoMapper;
using ERP_Toolkit.Application.DTOs;
using ERP_Toolkit.Domain.Entities;

namespace ERP_Toolkit.Application.Mappings;

// AutoMapper profile tells the library how to convert one type to another.
// Instead of manually writing: dto.Id = entity.Id; dto.Name = entity.Name; etc.
// AutoMapper does it automatically when property names match.

public class ErpModuleMappingProfile : Profile
{
    public ErpModuleMappingProfile()
    {
        // "Map FROM ErpModule TO ErpModuleDto"
        // Since all property names match, no extra config needed.
        CreateMap<ErpModule, ErpModuleDto>();
    }
}
2C — Queries (READ operations)
Create folder path Features/ErpModules/Queries/ → new file GetAllErpModulesQuery.cs:
csharpusing AutoMapper;
using ERP_Toolkit.Application.DTOs;
using ERP_Toolkit.Domain.Interfaces;
using MediatR;

namespace ERP_Toolkit.Application.Features.ErpModules.Queries;

// QUERY = a read operation. Queries never change data.
// This follows the CQRS pattern (Command Query Responsibility Segregation).
// Separating reads from writes makes the code easier to scale and maintain.

// The Query object: just a message/request. It carries no data for GET ALL.
// IRequest<T> tells MediatR: "when someone sends this query, return a List<ErpModuleDto>"
public record GetAllErpModulesQuery() : IRequest<List<ErpModuleDto>>;

// The Handler: this is where the actual work happens.
// MediatR finds this handler automatically and calls Handle() when the query is sent.
// IRequestHandler<TRequest, TResponse>
public class GetAllErpModulesHandler : IRequestHandler<GetAllErpModulesQuery, List<ErpModuleDto>>
{
    private readonly IErpModuleRepository _repository;
    private readonly IMapper _mapper;

    // Constructor injection — DI provides these automatically.
    // The handler doesn't know about EF Core. It only knows the interface contract.
    public GetAllErpModulesHandler(IErpModuleRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<List<ErpModuleDto>> Handle(GetAllErpModulesQuery request, CancellationToken ct)
    {
        var modules = await _repository.GetAllAsync(ct);

        // AutoMapper converts List<ErpModule> → List<ErpModuleDto>
        return _mapper.Map<List<ErpModuleDto>>(modules);
    }
}
Create GetErpModuleByIdQuery.cs in the same folder:
csharpusing AutoMapper;
using ERP_Toolkit.Application.DTOs;
using ERP_Toolkit.Domain.Interfaces;
using MediatR;

namespace ERP_Toolkit.Application.Features.ErpModules.Queries;

// This query carries an Id — we need it to find the specific module.
public record GetErpModuleByIdQuery(int Id) : IRequest<ErpModuleDto?>;

public class GetErpModuleByIdHandler : IRequestHandler<GetErpModuleByIdQuery, ErpModuleDto?>
{
    private readonly IErpModuleRepository _repository;
    private readonly IMapper _mapper;

    public GetErpModuleByIdHandler(IErpModuleRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<ErpModuleDto?> Handle(GetErpModuleByIdQuery request, CancellationToken ct)
    {
        var module = await _repository.GetByIdAsync(request.Id, ct);

        // If not found, return null. The controller will turn this into a 404.
        if (module is null) return null;

        return _mapper.Map<ErpModuleDto>(module);
    }
}
2D — Commands (WRITE operations)
Create folder Features/ErpModules/Commands/ → new file CreateErpModuleCommand.cs:
csharpusing AutoMapper;
using ERP_Toolkit.Application.DTOs;
using ERP_Toolkit.Domain.Entities;
using ERP_Toolkit.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace ERP_Toolkit.Application.Features.ErpModules.Commands;

// COMMAND = a write operation (Create, Update, Delete).
// It carries the data needed to perform the operation.
// Returns the newly created module as a DTO.
public record CreateErpModuleCommand(
    string ModuleName,
    string Description
) : IRequest<ErpModuleDto>;

// VALIDATOR: FluentValidation checks the command's data BEFORE the handler runs.
// This keeps validation rules in one place — not scattered across controllers.
// MediatR pipeline calls this automatically (configured in DependencyInjection.cs).
public class CreateErpModuleValidator : AbstractValidator<CreateErpModuleCommand>
{
    public CreateErpModuleValidator()
    {
        RuleFor(x => x.ModuleName)
            .NotEmpty().WithMessage("Module name is required.")
            .MaximumLength(100).WithMessage("Module name cannot exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");
    }
}

public class CreateErpModuleHandler : IRequestHandler<CreateErpModuleCommand, ErpModuleDto>
{
    private readonly IErpModuleRepository _repository;
    private readonly IMapper _mapper;

    public CreateErpModuleHandler(IErpModuleRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<ErpModuleDto> Handle(CreateErpModuleCommand request, CancellationToken ct)
    {
        // Use the Domain factory method — business rules for creation live there.
        var module = ErpModule.Create(request.ModuleName, request.Description);

        // Persist it via repository interface (Infrastructure does the actual DB work).
        var created = await _repository.AddAsync(module, ct);

        return _mapper.Map<ErpModuleDto>(created);
    }
}
Create UpdateErpModuleCommand.cs:
csharpusing ERP_Toolkit.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace ERP_Toolkit.Application.Features.ErpModules.Commands;

public record UpdateErpModuleCommand(
    int Id,
    string ModuleName,
    string Description,
    bool IsActive
) : IRequest<bool>; // Returns true = success, false = not found

public class UpdateErpModuleValidator : AbstractValidator<UpdateErpModuleCommand>
{
    public UpdateErpModuleValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Invalid module ID.");
        RuleFor(x => x.ModuleName)
            .NotEmpty().WithMessage("Module name is required.")
            .MaximumLength(100).WithMessage("Module name cannot exceed 100 characters.");
    }
}

public class UpdateErpModuleHandler : IRequestHandler<UpdateErpModuleCommand, bool>
{
    private readonly IErpModuleRepository _repository;

    public UpdateErpModuleHandler(IErpModuleRepository repository)
        => _repository = repository;

    public async Task<bool> Handle(UpdateErpModuleCommand request, CancellationToken ct)
    {
        var module = await _repository.GetByIdAsync(request.Id, ct);

        // If record doesn't exist, return false — controller sends 404.
        if (module is null) return false;

        // Call the Domain method — business rules for updating live in the Entity.
        // We never set properties directly from the handler.
        module.Update(request.ModuleName, request.Description, request.IsActive);

        await _repository.UpdateAsync(module, ct);
        return true;
    }
}
Create DeleteErpModuleCommand.cs:
csharpusing ERP_Toolkit.Domain.Interfaces;
using MediatR;

namespace ERP_Toolkit.Application.Features.ErpModules.Commands;

public record DeleteErpModuleCommand(int Id) : IRequest<bool>;

public class DeleteErpModuleHandler : IRequestHandler<DeleteErpModuleCommand, bool>
{
    private readonly IErpModuleRepository _repository;

    public DeleteErpModuleHandler(IErpModuleRepository repository)
        => _repository = repository;

    public async Task<bool> Handle(DeleteErpModuleCommand request, CancellationToken ct)
    {
        var module = await _repository.GetByIdAsync(request.Id, ct);
        if (module is null) return false;

        await _repository.DeleteAsync(module, ct);
        return true;
    }
}
2E — Validation Pipeline Behavior
Create folder Common/Behaviors/ → new file ValidationBehavior.cs:
csharpusing FluentValidation;
using MediatR;

namespace ERP_Toolkit.Application.Common.Behaviors;

// This is a MediatR Pipeline Behavior.
// Think of it like middleware — it runs BETWEEN the controller sending a command
// and the handler processing it.
// Flow: Controller → [ValidationBehavior runs here] → Handler
// If validation fails, an exception is thrown and the handler never runs.
// This means handlers can trust that incoming data is already valid.

public class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        => _validators = validators;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (!_validators.Any()) return await next(); // No validators? Move on.

        var context = new ValidationContext<TRequest>(request);

        // Run ALL validators and collect failures.
        var failures = _validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .ToList();

        if (failures.Any())
            throw new ValidationException(failures); // Caught by global error handler.

        return await next(); // All good — proceed to the handler.
    }
}
2F — DependencyInjection for Application layer
Create DependencyInjection.cs in the root of ERP_Toolkit.Application:
csharpusing ERP_Toolkit.Application.Common.Behaviors;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace ERP_Toolkit.Application;

// This static class is the Application layer's self-registration.
// It tells the DI container everything the Application layer needs.
// The API layer just calls AddApplication() — it doesn't need to know the details.

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        // MediatR scans the assembly and registers all IRequestHandler<,> automatically.
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));

        // AutoMapper scans the assembly and registers all Profile classes automatically.
        services.AddAutoMapper(assembly);

        // FluentValidation scans and registers all AbstractValidator<> classes.
        services.AddValidatorsFromAssembly(assembly);

        // Register the validation pipeline behavior.
        // Every command/query now passes through ValidationBehavior before its handler.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}

STEP 3 — Infrastructure Layer (ERP_Toolkit.Infrastructure)
Install packages:
powershelldotnet add ERP_Toolkit.Infrastructure/ERP_Toolkit.Infrastructure.csproj package Microsoft.EntityFrameworkCore
dotnet add ERP_Toolkit.Infrastructure/ERP_Toolkit.Infrastructure.csproj package Microsoft.EntityFrameworkCore.SqlServer
dotnet add ERP_Toolkit.Infrastructure/ERP_Toolkit.Infrastructure.csproj package Microsoft.EntityFrameworkCore.Tools
3A — DbContext
Create folder Persistence/ → new file ErpToolkitDbContext.cs:
csharpusing ERP_Toolkit.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP_Toolkit.Infrastructure.Persistence;

// DbContext is EF Core's main class — it represents a session with the database.
// It tracks changes to entities and translates LINQ into SQL.
// We put it in Infrastructure because it's a framework concern — Domain doesn't know it exists.

public class ErpToolkitDbContext : DbContext
{
    // Constructor receives DbContextOptions injected by DI.
    // This is how the connection string reaches EF Core without being hardcoded.
    public ErpToolkitDbContext(DbContextOptions<ErpToolkitDbContext> options)
        : base(options) { }

    // DbSet = represents the ErpModules table in the database.
    // EF Core uses this to generate queries like SELECT * FROM ErpModules.
    public DbSet<ErpModule> ErpModules => Set<ErpModule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // This scans the assembly for IEntityTypeConfiguration<T> classes
        // and applies them all — keeps DbContext clean.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ErpToolkitDbContext).Assembly);
    }
}
3B — Entity Configuration
Create folder Persistence/Configurations/ → new file ErpModuleConfiguration.cs:
csharpusing ERP_Toolkit.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP_Toolkit.Infrastructure.Persistence.Configurations;

// IEntityTypeConfiguration<T> lets you configure the database mapping
// for an entity in a dedicated class — keeps DbContext clean.
// This is where you define: table name, column names, constraints, indexes etc.

public class ErpModuleConfiguration : IEntityTypeConfiguration<ErpModule>
{
    public void Configure(EntityTypeBuilder<ErpModule> builder)
    {
        // Map to table named "ErpModules"
        builder.ToTable("ErpModules");

        // Primary key
        builder.HasKey(x => x.Id);

        // ModuleName: required, max 100 chars
        builder.Property(x => x.ModuleName)
            .IsRequired()
            .HasMaxLength(100);

        // Description: optional, max 500 chars
        builder.Property(x => x.Description)
            .HasMaxLength(500);

        // IsActive, CreatedAt, UpdatedAt: required (non-nullable)
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        // Unique index on ModuleName — no duplicates in ERP system
        builder.HasIndex(x => x.ModuleName).IsUnique();
    }
}
3C — Repository Implementation
Create folder Repositories/ → new file ErpModuleRepository.cs:
csharpusing ERP_Toolkit.Domain.Entities;
using ERP_Toolkit.Domain.Interfaces;
using ERP_Toolkit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP_Toolkit.Infrastructure.Repositories;

// This class IMPLEMENTS the IErpModuleRepository interface from Domain.
// Domain defined the contract. Infrastructure fulfills it using EF Core.
// If tomorrow you switch from EF Core to Dapper, you only change this file —
// nothing in Domain or Application needs to change at all.

public class ErpModuleRepository : IErpModuleRepository
{
    private readonly ErpToolkitDbContext _context;

    public ErpModuleRepository(ErpToolkitDbContext context)
        => _context = context;

    public async Task<ErpModule?> GetByIdAsync(int id, CancellationToken ct)
        // FirstOrDefaultAsync returns null if not found — safe, no exception.
        => await _context.ErpModules.FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IReadOnlyList<ErpModule>> GetAllAsync(CancellationToken ct)
        // AsNoTracking: EF Core won't track these for change detection.
        // Use it on read-only queries for better performance.
        => await _context.ErpModules.AsNoTracking().ToListAsync(ct);

    public async Task<ErpModule> AddAsync(ErpModule module, CancellationToken ct)
    {
        await _context.ErpModules.AddAsync(module, ct);
        await _context.SaveChangesAsync(ct);  // Writes to database
        return module; // EF Core has now populated the Id from the DB
    }

    public async Task UpdateAsync(ErpModule module, CancellationToken ct)
    {
        // EF Core is already tracking this entity (we fetched it earlier in the handler).
        // SaveChangesAsync detects what changed and generates UPDATE SQL automatically.
        _context.ErpModules.Update(module);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(ErpModule module, CancellationToken ct)
    {
        _context.ErpModules.Remove(module);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken ct)
        // AnyAsync is faster than fetching the whole entity just to check existence.
        => await _context.ErpModules.AnyAsync(m => m.Id == id, ct);
}
3D — DependencyInjection for Infrastructure layer
Create DependencyInjection.cs in the root of ERP_Toolkit.Infrastructure:
csharpusing ERP_Toolkit.Domain.Interfaces;
using ERP_Toolkit.Infrastructure.Persistence;
using ERP_Toolkit.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP_Toolkit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register EF Core with SQL Server.
        // AddDbContext registers it as Scoped by default — one instance per HTTP request.
        // This is correct because DbContext is NOT thread-safe.
        services.AddDbContext<ErpToolkitDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("ErpDatabase"),
                b => b.MigrationsAssembly("ERP_Toolkit.Infrastructure") // Migrations live here
            )
        );

        // Register repository: when anyone asks for IErpModuleRepository,
        // give them an ErpModuleRepository. Scoped = one per HTTP request.
        services.AddScoped<IErpModuleRepository, ErpModuleRepository>();

        return services;
    }
}

STEP 4 — API Layer (ERP_Toolkit)
4A — Global Error Handler Middleware
Create folder Middleware/ → new file ExceptionHandlingMiddleware.cs:
csharpusing FluentValidation;
using System.Net;
using System.Text.Json;

namespace ERP_Toolkit.Middleware;

// Middleware sits in the HTTP pipeline and wraps every request.
// Without this, unhandled exceptions return ugly 500 errors with stack traces.
// With this, validation errors return clean 400 JSON, not-found returns 404 etc.
// Controllers never need try-catch blocks — this handles everything globally.

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context); // Try to process the request normally
        }
        catch (ValidationException ex)
        {
            // FluentValidation threw this from our ValidationBehavior pipeline
            _logger.LogWarning("Validation failed: {Errors}", ex.Errors);
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            context.Response.ContentType = "application/json";

            var errors = ex.Errors.Select(e => new { e.PropertyName, e.ErrorMessage });
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { errors }));
        }
        catch (ArgumentException ex)
        {
            // Thrown by Domain entity methods (e.g. empty module name)
            _logger.LogWarning("Argument error: {Message}", ex.Message);
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = ex.Message }));
        }
        catch (Exception ex)
        {
            // Anything else — log it, return generic 500
            _logger.LogError(ex, "Unhandled exception occurred.");
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = "An unexpected error occurred." }));
        }
    }
}
4B — Controller
Create Controllers/ErpModulesController.cs:
csharpusing ERP_Toolkit.Application.Features.ErpModules.Commands;
using ERP_Toolkit.Application.Features.ErpModules.Queries;
using MediatR;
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
4C — Program.cs
csharpusing ERP_Toolkit.Application;
using ERP_Toolkit.Infrastructure;
using ERP_Toolkit.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ---------- Register Services ----------

// Calls AddApplication() from ERP_Toolkit.Application/DependencyInjection.cs
// Registers: MediatR, AutoMapper, FluentValidation, ValidationBehavior
builder.Services.AddApplication();

// Calls AddInfrastructure() from ERP_Toolkit.Infrastructure/DependencyInjection.cs
// Registers: DbContext (EF Core + SQL Server), Repository implementations
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ---------- Build the app ----------
var app = builder.Build();

// Register our global error handler — must be FIRST in the pipeline
// so it can catch exceptions from everything that comes after it.
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
4D — appsettings.json
json{
  "ConnectionStrings": {
    "ErpDatabase": "Server=YOUR_SERVER;Database=YOUR_ERP_DB;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}

STEP 5 — Run migrations and create the table
Run these in Package Manager Console:
powershell# Creates a migration file describing the database schema
dotnet ef migrations add InitialCreate --project ERP_Toolkit.Infrastructure --startup-project ERP_Toolkit

# Applies the migration — actually creates the table in SQL Server
dotnet ef database update --project ERP_Toolkit.Infrastructure --startup-project ERP_Toolkit

The complete picture — how one request flows
Here's what happens when you call POST /api/erpmodules:
1. HTTP POST arrives at ErpModulesController.Create()
2. Controller sends CreateErpModuleCommand to MediatR
3. MediatR runs ValidationBehavior → FluentValidation checks the data
4. If valid → MediatR calls CreateErpModuleHandler.Handle()
5. Handler calls ErpModule.Create() — Domain enforces business rules
6. Handler calls IErpModuleRepository.AddAsync()
7. Infrastructure's ErpModuleRepository receives the call
8. EF Core inserts into SQL Server, gets back the new Id
9. Handler maps ErpModule → ErpModuleDto via AutoMapper
10. Controller returns 201 Created with the DTO
Every layer only knows about the layer directly inside it. That's Clean Architecture.