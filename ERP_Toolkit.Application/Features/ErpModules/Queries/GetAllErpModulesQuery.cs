using AutoMapper;
using ERP_Toolkit.Application.DTOs;
using ERP_Toolkit.Domain.Interfaces;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace ERP_Toolkit.Application.Features.ErpModules.Queries
{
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
}