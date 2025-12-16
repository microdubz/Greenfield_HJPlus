using HjPlus.Core.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HjPlus.Core.Services
{
    public static class WeekAllocationCalculator
    {
        private static readonly CalendarWeekRule WeekRule = CalendarWeekRule.FirstDay;
        private static readonly DayOfWeek FirstDayOfWeek = DayOfWeek.Monday;

        // Most már megkapja a kivételeket is paraméterben!
        public static List<WeekAllocation> CalculateWithWorkDays(int year, List<SpecialDate> specialDates)
        {
            var allocations = new List<WeekAllocation>();
            var culture = CultureInfo.CurrentCulture;

            // Gyorskereső a kivételekhez (Dátum -> Munkanap-e?)
            var specialDaysMap = specialDates.ToDictionary(d => d.Date.Date, d => d.IsWorkDay);

            var lastDayOfYear = new DateTime(year, 12, 31);
            var numWeeks = culture.Calendar.GetWeekOfYear(lastDayOfYear, WeekRule, FirstDayOfWeek);

            // Évvégi korrekciók (ugyanaz, mint eddig)
            if (numWeeks <= 1) numWeeks = 52;
            if (numWeeks == 53 && culture.Calendar.GetWeekOfYear(new DateTime(year, 1, 1), WeekRule, FirstDayOfWeek) == 1) numWeeks = 52;

            for (int week = 1; week <= numWeeks; week++)
            {
                var firstDayOfWeek = GetFirstDayOfWeek(year, week);

                // Segédlista a hét munkanapjainak tárolására
                var workDaysInWeek = new List<DateTime>();

                for (int dayIndex = 0; dayIndex < 7; dayIndex++)
                {
                    var date = firstDayOfWeek.AddDays(dayIndex);

                    // --- MUNKANAP LOGIKA ---
                    bool isWorkDay = false;

                    if (specialDaysMap.TryGetValue(date.Date, out bool isSpecialWorkDay))
                    {
                        // Ha benne van a kivétellistában, akkor az a döntő
                        isWorkDay = isSpecialWorkDay;
                    }
                    else
                    {
                        // Ha nincs, akkor Hétfő-Péntek munkanap, Hétvége pihenő
                        isWorkDay = (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday);
                    }

                    if (isWorkDay)
                    {
                        workDaysInWeek.Add(date);
                    }
                }

                // Ha nincs munkanap a héten (pl. Karácsony hete szabadságokkal?), akkor nincs súlyozás
                if (workDaysInWeek.Count == 0) continue;

                // Csoportosítás hónapok szerint
                var monthGroups = workDaysInWeek.GroupBy(d => d.Month);

                foreach (var group in monthGroups)
                {
                    int month = group.Key;
                    int workDaysInMonth = group.Count();

                    // Képlet: (Hónaphoz tartozó munkanapok) / (Hét összes munkanapja)
                    double weight = Math.Round((double)workDaysInMonth / workDaysInWeek.Count, 4);

                    // Csak az aktuális évhez tartozókat mentjük
                    if (group.First().Year == year)
                    {
                        allocations.Add(new WeekAllocation
                        {
                            Year = year,
                            WeekNumber = week,
                            Month = month,
                            Weight = weight,
                            WorkDays = workDaysInMonth // Eltároljuk, hány nap
                        });
                    }
                }
            }

            return allocations;
        }

        private static DateTime GetFirstDayOfWeek(int year, int week)
        {
            var jan1 = new DateTime(year, 1, 1);
            int daysOffset = FirstDayOfWeek - jan1.DayOfWeek;
            var firstMonday = jan1.AddDays(daysOffset);
            return firstMonday.AddDays((week - 1) * 7);
        }
    }
}