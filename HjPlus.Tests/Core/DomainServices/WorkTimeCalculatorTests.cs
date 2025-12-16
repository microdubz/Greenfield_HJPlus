using System;
using System.Collections.Generic;
using HjPlus.Core.DomainServices;
using HjPlus.Core.Entities;
using HjPlus.Core.Enums;
using Xunit;

namespace HjPlus.Tests.Core.DomainServices
{
    public class WorkTimeCalculatorTests
    {
        private readonly WorkTimeCalculatorService _calculator;

        public WorkTimeCalculatorTests()
        {
            _calculator = new WorkTimeCalculatorService();
        }

        [Fact]
        public void CalculateExpectedMonthlyHours_ShouldHandleStatusChangeAndOvertime()
        {
            // ARRANGE (Előkészítés)

            // 1. Dolgozó definíciója
            var employee = new Employee { Name = "Teszt Elek", Id = 1 };

            // 2. Státusz történet: Hó elején TELJES, 15-től RÉSZ_60
            employee.StatusHistory = new List<EmployeeStatusHistory>
            {
                new EmployeeStatusHistory
                {
                    StartDate = new DateTime(2024, 1, 1),
                    Status = EmploymentType.FullTime // 100% -> 8 óra
                },
                new EmployeeStatusHistory
                {
                    StartDate = new DateTime(2024, 1, 15),
                    Status = EmploymentType.PartTime60 // 60% -> 4.8 óra
                }
            };

            // 3. Túlóra: Jan 10-én 2 óra
            employee.OvertimeRecords = new List<OvertimeRecord>
            {
                new OvertimeRecord
                {
                    Date = new DateTime(2024, 1, 10),
                    Hours = 2
                }
            };

            // 4. Heti beosztások (WeekAllocation) - Hónap szimuláció
            // Tegyük fel: Január, 4 hét.
            // 1. hét: 5 munkanap, 100% súly (Teljes hét)
            // 2. hét: 5 munkanap, 100% súly (Itt van a túlóra)
            // 3. hét: 5 munkanap, 100% súly (Itt vált státuszt!)
            // 4. hét: 5 munkanap, 100% súly
            var allocations = new List<WeekAllocation>
            {
                new WeekAllocation { WeekNumber = 1, WorkDays = 5, Weight = 1.0 },
                new WeekAllocation { WeekNumber = 2, WorkDays = 5, Weight = 1.0 }, // Túlóra itt
                new WeekAllocation { WeekNumber = 3, WorkDays = 5, Weight = 1.0 }, // Státuszváltás itt
                new WeekAllocation { WeekNumber = 4, WorkDays = 5, Weight = 1.0 }
            };

            // ACT (Végrehajtás)
            // Megjegyzés: A kalkulátorunk jelenlegi egyszerűsített logikája szerint
            // a HETEKET nézi, és a hét utolsó ismert státuszával számol.
            // Ez egy fontos viselkedésbeli teszt: hogyan kezeli a heti váltást?
            var result = _calculator.CalculateExpectedMonthlyHours(employee, 2024, 1, allocations);

            // ASSERT (Ellenőrzés)

            // Várható eredmény számítása kézzel a logika alapján:
            // 1. hét (Teljes): 5 nap * 8 óra * 1.0 = 40 óra
            // 2. hét (Teljes): 5 nap * 8 óra * 1.0 = 40 óra + 2 óra túlóra * 1.0 súly = 42 óra
            // 3. hét (Részmunka): Mivel 15-e (hétfő) után vált, a 3. hét már RÉSZ_60.
            //    5 nap * 8 óra * 0.6 = 24 óra.
            // 4. hét (Részmunka): 5 nap * 8 óra * 0.6 = 24 óra.

            // Összesen: 40 + 42 + 24 + 24 = 130 óra.

            Assert.Equal(130, result);
        }

        [Fact]
        public void CalculateExpectedMonthlyHours_ShouldReturnZero_ForUnpaidLeave()
        {
            // ARRANGE
            var employee = new Employee { Name = "Fizetés Nélküli Ferenc", Id = 2 };
            employee.StatusHistory = new List<EmployeeStatusHistory>
            {
                new EmployeeStatusHistory
                {
                    StartDate = new DateTime(2024, 1, 1),
                    Status = EmploymentType.UnpaidLeave
                }
            };

            var allocations = new List<WeekAllocation>
            {
                new WeekAllocation { WeekNumber = 1, WorkDays = 5, Weight = 1.0 }
            };

            // ACT
            var result = _calculator.CalculateExpectedMonthlyHours(employee, 2024, 1, allocations);

            // ASSERT
            Assert.Equal(0, result);
        }
    }
}