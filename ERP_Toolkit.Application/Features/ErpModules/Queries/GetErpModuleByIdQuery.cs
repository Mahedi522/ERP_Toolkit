using AutoMapper;
using ERP_Toolkit.Application.DTOs;
using ERP_Toolkit.Domain.Interfaces;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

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