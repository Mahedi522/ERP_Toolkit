using ERP_Toolkit.Domain.Interfaces;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace ERP_Toolkit.Application.Features.ErpModules.Commands;

public record DeleteErpModuleCommand(int Id) : IRequest<bool>;

public class DeleteErpModuleHandler : IRequestHandler<DeleteErpModuleCommand, bool>
{
    private readonly IErpModuleRepository _repository;

    public DeleteErpModuleHandler(IErpModuleRepository repository) => _repository = repository;

    public async Task<bool> Handle(DeleteErpModuleCommand request, CancellationToken ct)
    {
        var module = await _repository.GetByIdAsync(request.Id, ct);
        if (module is null) return false;

        await _repository.DeleteAsync(module, ct);
        return true;
    }
}