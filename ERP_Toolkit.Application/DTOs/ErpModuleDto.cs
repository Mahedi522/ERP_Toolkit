using System;
using System.Collections.Generic;
using System.Text;

namespace ERP_Toolkit.Application.DTOs
{
    public class ErpModuleDto
    {
        public int Id { get; set; }
        public string ModuleName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
