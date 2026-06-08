using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace ERP_Toolkit.Domain.Entities
{
    public class ErpModule
    {
        //[Key]
        //[DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public string ModuleName { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public bool IsActive { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? UpdatedAt { get; private set; }


        // Private constructor — nobody can do "new ErpModule()" from outside.
        // Forces use of the static Create() factory method below.
        private ErpModule() { }


        // Factory method: the only way to create a new ErpModule.
        // Validates data before the object even exists.
        public static ErpModule Create(string moduleName, string description)
        {
            if (string.IsNullOrWhiteSpace(moduleName))
            {
                throw new ArgumentException("Module name is required.");
            }

            return new ErpModule()
            {
                ModuleName = moduleName,
                Description = description,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
        }

        // Update method: the only way to change an existing ErpModule's data.
        // All business rules for updating live here.
        public void Update(string moduleName, string description, bool isActive)
        {
            if (string.IsNullOrWhiteSpace(moduleName))
                throw new ArgumentException("Module name is required.");

            ModuleName = moduleName;
            Description = description;
            IsActive = isActive;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
