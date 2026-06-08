using AutoMapper;
using ERP_Toolkit.Application.DTOs;
using ERP_Toolkit.Domain.Entities;

namespace ERP_Toolkit.Application.Mappings
{
    public class ErpModuleMappingProfile : Profile
    {
        public ErpModuleMappingProfile()
        {
            // "Map FROM ErpModule TO ErpModuleDto"
            // Since all property names match, no extra config needed.
            CreateMap<ErpModule, ErpModuleDto>();
        }
    }
}
