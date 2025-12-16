using System;

namespace HjPlus.Core.Entities
{
    public class OvertimeRecord
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public DateTime Date { get; set; }
        public int Hours { get; set; }

        public Employee? Employee { get; set; }
    }
}