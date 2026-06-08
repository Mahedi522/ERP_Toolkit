using ERP_Toolkit.Domain.Entities;
using ERP_Toolkit.Domain.Interfaces;
using ERP_Toolkit.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace ERP_Toolkit.Infrastructure.Repositories;

// This class IMPLEMENTS the IErpModuleRepository interface from Domain.
// Domain defined the contract. Infrastructure fulfills it using EF Core.
// If tomorrow you switch from EF Core to Dapper, you only change this file —
// nothing in Domain or Application needs to change at all.

public class ErpModuleRepository : IErpModuleRepository
{
    private readonly ErpToolkitDbContext _context;

    public ErpModuleRepository(ErpToolkitDbContext context) => _context = context;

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