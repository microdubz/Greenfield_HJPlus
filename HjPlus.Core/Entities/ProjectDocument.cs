using System;

namespace HjPlus.Core.Entities
{
    public class ProjectDocument
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public string FileName { get; set; } = string.Empty;      // Eredeti név (pl. szamla_123.pdf)
        public string FilePath { get; set; } = string.Empty;      // Relatív útvonal (pl. Projects/10/Invoices/szamla_123.pdf)
        public string Category { get; set; } = "Számla";          // Kategória (Számla, Specifikáció, stb.)
        public DateTime UploadDate { get; set; } = DateTime.Now;
    }
}