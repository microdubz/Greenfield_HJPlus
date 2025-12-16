using System.Collections.Generic;

namespace HjPlus.Core.Entities
{
    public class Project
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty; // ProjektNev
        public string TopicNumber { get; set; } = string.Empty; // TemaSzam
        public string VgnNumber { get; set; } = string.Empty; // VgnTsz
        public string Customer { get; set; } = string.Empty; // Megrendelo
        public string Status { get; set; } = string.Empty; // Status
        public DateTime? Deadline { get; set; }            // Határidő
        public decimal PlannedMaterialCost { get; set; }   // Tervezett anyagköltség (Ft)

        public string DefaultAdministrator { get; set; } = string.Empty; // ÚJ: Alapértelmezett ügyintéző

        // Kapcsolódó kódok a téma azonosításához
        public ICollection<ProjectTopicCode> TopicCodes { get; set; } = new List<ProjectTopicCode>();
        // KAPCSOLATOK:
        public List<ProjectHourBudget> HourBudgets { get; set; } = new();
        public List<ProjectDocument> Documents { get; set; } = new();

        public string DefaultInvoiceDescription { get; set; } = string.Empty;
        public int? DefaultCostCenterId { get; set; }
        public CostCenter? DefaultCostCenter { get; set; }
    }
}