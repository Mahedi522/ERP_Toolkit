using System;
using System.Collections.Generic;
using System.Text;
using ERP_Toolkit.Domain.Entities;

namespace ERP_Toolkit.Domain.Interfaces
{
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
}
