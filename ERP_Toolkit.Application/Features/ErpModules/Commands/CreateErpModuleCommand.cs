using AutoMapper;
using ERP_Toolkit.Application.DTOs;
using ERP_Toolkit.Domain.Entities;
using ERP_Toolkit.Domain.Interfaces;
using FluentValidation;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace ERP_Toolkit.Application.Features.ErpModules.Commands;

// COMMAND = a write operation (Create, Update, Delete).
// It carries the data needed to perform the operation.
// Returns the newly created module as a DTO.
public record CreateErpModuleCommand(string ModuleName, string Description) : IRequest<ErpModuleDto>;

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