using ERP_Toolkit.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ERP_Toolkit.Infrastructure.Persistence;

// DbContext is EF Core's main class — it represents a session with the database.
// It tracks changes to entities and translates LINQ into SQL.
// We put it in Infrastructure because it's a framework concern — Domain doesn't know it exists.

public class ErpToolkitDbContext : DbContext
{
    // Constructor receives DbContextOptions injected by DI.
    // This is how the connection string reaches EF Core without being hardcoded.
    public ErpToolkitDbContext(DbContextOptions<ErpToolkitDbContext> options) : base(options) { }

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