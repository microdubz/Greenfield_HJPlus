using System;

namespace HjPlus.Core.Entities
{
    public class WorkLog
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public DateTime Date { get; set; } // Az Excelben Év/Hét van, konvertálni kell dátumtartományra vagy tárolni az Év/Hét párost
        public int Year { get; set; }
        public int WeekNumber { get; set; }

        public double Hours { get; set; }
        public string Activity { get; set; } = string.Empty; // Tevékenység
        public string TopicCode { get; set; } = string.Empty; // Témakód
        public string Description { get; set; } = string.Empty; // Leírás

        public int? ProjectId { get; set; } // Opcionális, ha felismertük a projektet
        public Project? Project { get; set; }
        public Employee? Employee { get; set; }
    }
}