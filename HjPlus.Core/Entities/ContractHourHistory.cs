using System;

namespace HjPlus.Core.Entities
{
    public class ContractHourHistory
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public DateTime StartDate { get; set; }
        public int WeeklyHours { get; set; } // Pl. 40, 24, stb.

        public Employee? Employee { get; set; }
    }
}