using ERP_Toolkit.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace ERP_Toolkit.Infrastructure.Persistence.Configurations;

// IEntityTypeConfiguration<T> lets you configure the database mapping
// for an entity in a dedicated class — keeps DbContext clean.
// This is where you define: table name, column names, constraints, indexes etc.

public class ErpModuleConfiguration : IEntityTypeConfiguration<ErpModule>
{
    public void Configure(EntityTypeBuilder<ErpModule> builder)
    {
        // Map to table named "ErpModules"
        builder.ToTable("ErpModules");

        // Primary key
        builder.HasKey(x => x.Id);

        // ModuleName: required, max 100 chars
        builder.Property(x => x.ModuleName)
            .IsRequired()
            .HasMaxLength(100);

        // Description: optional, max 500 chars
        builder.Property(x => x.Description)
            .HasMaxLength(500);

        // IsActive, CreatedAt, UpdatedAt: required (non-nullable)
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        // Unique index on ModuleName — no duplicates in ERP system
        builder.HasIndex(x => x.ModuleName).IsUnique();
    }
}