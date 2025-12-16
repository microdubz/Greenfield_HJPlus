using System.Collections.Generic;
using HjPlus.Core.Entities;

namespace HjPlus.Core.DTOs
{
    // Egy dolgozó megfelelőségi státusza
    public class EmployeeComplianceDto
    {
        public Employee Employee { get; set; } = new();
        public bool IsCompliant => WeeklyDiscrepancies.Count == 0;
        public List<WeeklyDiscrepancy> WeeklyDiscrepancies { get; set; } = new();
    }

    // A heti eltérés részletei
    public class WeeklyDiscrepancy
    {
        public int Year { get; set; }
        public int WeekNumber { get; set; }
        public double ExpectedHours { get; set; }
        public double ActualHours { get; set; }
        public double Difference => ActualHours - ExpectedHours;

        // Segédszöveg a UI-nak (pl. "Hiány" vagy "Többlet")
        public string StatusLabel => Difference < 0 ? "HIÁNY" : "TÖBBLET";
    }
}