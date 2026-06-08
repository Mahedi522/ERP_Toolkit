using ERP_Toolkit.Domain.Interfaces;
using FluentValidation;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace ERP_Toolkit.Application.Features.ErpModules.Commands;
public record UpdateErpModuleCommand(int Id, string ModuleName, string Description, bool IsActive) : IRequest<bool>; // Returns true = success, false = not found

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

    public UpdateErpModuleHandler(IErpModuleRepository repository) => _repository = repository;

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