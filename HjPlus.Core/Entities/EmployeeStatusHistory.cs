using System;
using HjPlus.Core.Enums;

namespace HjPlus.Core.Entities
{
    public class EmployeeStatusHistory
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public DateTime StartDate { get; set; }
        public EmploymentType Status { get; set; }

        public Employee? Employee { get; set; }
    }
}