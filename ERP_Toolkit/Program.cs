using ERP_Toolkit.Application;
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


//var builder = WebApplication.CreateBuilder(args);

//// Add services to the container.

//builder.Services.AddControllers();
//// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
//builder.Services.AddOpenApi();

//var app = builder.Build();

//// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
//    app.MapOpenApi();
//}

//app.UseHttpsRedirection();

//app.UseAuthorization();

//app.MapControllers();

//app.Run();
