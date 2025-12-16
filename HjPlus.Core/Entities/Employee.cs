using System;
using System.Collections.Generic;

namespace HjPlus.Core.Entities
{
    public class Employee
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        // Navigációs tulajdonságok (History)
        public ICollection<EmployeeStatusHistory> StatusHistory { get; set; } = new List<EmployeeStatusHistory>();
        public ICollection<ContractHourHistory> ContractHistory { get; set; } = new List<ContractHourHistory>();
        public ICollection<OvertimeRecord> OvertimeRecords { get; set; } = new List<OvertimeRecord>();

        // A napi jelentések (Excelből jövő adatok)
        public ICollection<WorkLog> WorkLogs { get; set; } = new List<WorkLog>();
    }
}