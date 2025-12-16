using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HjPlus.Core.Entities;
using HjPlus.Core.Enums;

namespace HjPlus.Core.DomainServices
{
    public class WorkTimeCalculatorService
    {
        private const double DailyHours = 8.0;

        public double CalculateExpectedMonthlyHours(
            Employee employee,
            int year,
            int month,
            List<WeekAllocation> monthAllocations)
        {
            double totalHours = 0;

            // Csoportosítjuk a heteket, mert egy héthez több rekord is tartozhat (pl. split days)
            var allocationByWeek = monthAllocations
                .GroupBy(w => w.WeekNumber)
                .ToDictionary(g => g.Key, g => g.ToList());

            // 1. Túlórák feldolgozása
            foreach (var overtime in employee.OvertimeRecords.Where(o => o.Date.Year == year))
            {
                var (isoYear, weekNum) = GetIsoWeek(overtime.Date);
                // Csak akkor adjuk hozzá, ha az adott hét szerepel a havi allokációban
                if (allocationByWeek.TryGetValue(weekNum, out var allocations))
                {
                    // Ha a hét több részre van bontva (hónapváltás miatt), 
                    // az átlagos súllyal vagy az elsővel számolunk.
                    // Egyszerűsítés: vesszük a hét maximális súlyát (általában 1.0 vagy arányos)
                    double weight = allocations.Max(a => a.Weight);
                    totalHours += overtime.Hours * weight;
                }
            }

            // 2. Rendszeres munkaidő számítása
            foreach (var weekGroup in allocationByWeek)
            {
                int weekNum = weekGroup.Key;
                var allocations = weekGroup.Value;

                // Meghatározzuk a hét kezdő dátumát
                DateTime weekStartDate = GetFirstDateOfWeek(year, weekNum);

                // Megkeressük, mi volt a státusz ezen a héten
                var activeStatus = GetActiveStatusForDate(employee.StatusHistory, weekStartDate);
                double workPercentage = GetWorkPercentage(activeStatus);

                if (workPercentage > 0)
                {
                    // A héten ledolgozandó napok összege (WorkDays)
                    double totalWorkDaysInWeek = allocations.Sum(a => a.WorkDays);

                    // Képlet: Munkanapok * 8 óra * Munkaidő% (pl. 0.6)
                    totalHours += totalWorkDaysInWeek * DailyHours * workPercentage;
                }
            }

            return totalHours;
        }

        private EmploymentType GetActiveStatusForDate(ICollection<EmployeeStatusHistory> history, DateTime date)
        {
            // Megkeressük azt a bejegyzést, ami a dátum előtt vagy aznap kezdődött.
            // A legkésőbbi ilyet vesszük (ez az érvényes).
            var status = history
                .Where(h => h.StartDate <= date)
                .OrderByDescending(h => h.StartDate)
                .FirstOrDefault();

            return status?.Status ?? EmploymentType.FullTime; // Ha nincs adat, alapértelmezett a Teljes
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

        private (int Year, int WeekNumber) GetIsoWeek(DateTime date)
        {
            var calendar = CultureInfo.CurrentCulture.Calendar;
            var day = calendar.GetDayOfWeek(date);
            if (day >= DayOfWeek.Monday && day <= DayOfWeek.Wednesday)
            {
                date = date.AddDays(3);
            }
            return (date.Year, calendar.GetWeekOfYear(date, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday));
        }

        // SEGÉDFÜGGVÉNY: Visszaadja egy ISO hét hétfőjét
        public static DateTime GetFirstDateOfWeek(int year, int weekOfYear)
        {
            DateTime jan1 = new DateTime(year, 1, 1);
            int daysOffset = DayOfWeek.Thursday - jan1.DayOfWeek;

            DateTime firstThursday = jan1.AddDays(daysOffset);
            var cal = CultureInfo.CurrentCulture.Calendar;
            int firstWeek = cal.GetWeekOfYear(firstThursday, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);

            var weekNum = weekOfYear;
            if (firstWeek <= 1)
            {
                weekNum -= 1;
            }

            var result = firstThursday.AddDays(weekNum * 7);
            return result.AddDays(-3);
        }
    }
}