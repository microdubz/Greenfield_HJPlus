using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HjPlus.Core.DTOs;
using HjPlus.Core.Entities;
using HjPlus.Core.Enums;

namespace HjPlus.Core.DomainServices
{
    public class ComplianceCalculatorService
    {
        private const double DailyHours = 8.0;

        public EmployeeComplianceDto CheckEmployee(
            Employee employee,
            List<WeekAllocation> yearAllocations, // MÓDOSÍTVA: Teljes év
            int targetMonth,                      // ÚJ: Melyik hónapot vizsgáljuk
            List<WorkLog> employeeLogs)
        {
            var result = new EmployeeComplianceDto { Employee = employee };

            var now = DateTime.Now;
            int currentYear = now.Year;
            // Az aktuális hét meghatározása (ISO 8601 szerint)
            int currentWeek = ISOWeek.GetWeekOfYear(now);

            // 1. Kiválasztjuk azokat a heteket, amik érintik a vizsgált hónapot
            // (Distinct, mert egy hét többször is szerepelhet a listában, ha osztott)
            var weeksToAnalyze = yearAllocations
                .Where(wa => wa.Month == targetMonth)
                .Select(wa => wa.WeekNumber)
                .Distinct()
                .ToList();

            foreach (var weekNum in weeksToAnalyze)
            {
                // 2. Összeszedjük a hét MINDEN darabját az évből
                // (Így kapjuk meg a 27. hétnél a júniusi ÉS júliusi napokat is)
                var weekParts = yearAllocations.Where(wa => wa.WeekNumber == weekNum).ToList();

                if (!weekParts.Any()) continue;

                // Az évszámot vesszük az egyik darabból (feltételezzük, hogy egy éven belül vagyunk)
                int year = weekParts.First().Year;

                // --- SZABÁLY: Jövőbeli/Jelenlegi hét kihagyása ---
                if (year > currentYear) continue;
                if (year == currentYear && weekNum >= currentWeek) continue;

                // 3. Tervezett óra számítása a TELJES hétre
                // Összeadjuk a munkanapokat az összes darabból (pl. 1 + 4 = 5 nap)
                int totalWorkDaysInWeek = weekParts.Sum(wp => wp.WorkDays);

                // Státusz lekérdezése (a hét közepére becsülve)
                var weekDate = ISOWeek.ToDateTime(year, weekNum, DayOfWeek.Wednesday);
                var status = GetActiveStatusForDate(employee.StatusHistory, weekDate);

                double workRatio = GetWorkPercentage(status);
                double expected = totalWorkDaysInWeek * DailyHours * workRatio;

                // Ha nincs elvárás (pl. 0 órás), kihagyjuk
                if (expected < 0.01) continue;

                // 4. Tény óra számítása (Ez eddig is heti szintű volt)
                double actual = employeeLogs
                    .Where(l => l.Year == year && l.WeekNumber == weekNum)
                    .Sum(l => l.Hours);

                // 5. Összehasonlítás
                if (Math.Abs(expected - actual) > 0.1)
                {
                    result.WeeklyDiscrepancies.Add(new WeeklyDiscrepancy
                    {
                        Year = year,
                        WeekNumber = weekNum,
                        ExpectedHours = Math.Round(expected, 1),
                        ActualHours = Math.Round(actual, 1)
                    });
                }
            }

            return result;
        }

        private EmploymentType GetActiveStatusForDate(ICollection<EmployeeStatusHistory> history, DateTime date)
        {
            var status = history
                .Where(h => h.StartDate <= date)
                .OrderByDescending(h => h.StartDate)
                .FirstOrDefault();
            return status?.Status ?? EmploymentType.FullTime;
        }

        private double GetWorkPercentage(EmploymentType status)
        {
            return status switch
            {
                EmploymentType.FullTime => 1.0,
                EmploymentType.PartTime60 => 0.6,
                EmploymentType.PartTime50 => 0.5,
                EmploymentType.Individual => 0.0,
                EmploymentType.UnpaidLeave => 0.0,
                EmploymentType.Terminated => 0.0,
                _ => 1.0
            };
        }
    }
}