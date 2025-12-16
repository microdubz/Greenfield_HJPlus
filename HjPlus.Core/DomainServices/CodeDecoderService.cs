using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HjPlus.Core.Entities;

namespace HjPlus.Core.DomainServices
{
    public class DecodedInfo
    {
        public string ActivityName { get; set; } = "Ismeretlen tevékenység";
        public string ComponentName { get; set; } = "Ismeretlen részegység";
        public string FullDescription => $"{ComponentName} - {ActivityName}";
        public bool IsSuccess { get; set; }
    }

    public class CodeDecoderService
    {
        // JAVÍTÁS: Kivettük az AppDbContext-et, mert a Core nem láthatja az Infrastructure-t.
        // Helyette a memóriában lévő Dictionary-ket használjuk, amit az Initialize tölt fel.

        private Dictionary<string, string> _activityMap = new();
        private Dictionary<string, string> _componentMap = new();

        public void Initialize(List<ActivityDefinition> activities, List<ProjectComponent> components)
        {
            // Adatok betöltése a gyorskeresőbe
            _activityMap = activities.ToDictionary(a => a.Code, a => a.Name);

            // Kulcs: "XXX-ZZ" formátum
            // Figyelünk arra, hogy egyedi kulcsok legyenek (ha véletlenül duplikáció van az DB-ben, a GroupBy megoldja)
            _componentMap = components
                .GroupBy(c => $"{c.Prefix}-{c.Suffix}")
                .ToDictionary(g => g.Key, g => g.First().Name);
        }

        public DecodedInfo Decode(string rawCode)
        {
            var result = new DecodedInfo();
            if (string.IsNullOrWhiteSpace(rawCode)) return result;

            // Várt formátum: XXX-YYZZ (Pl. 000-5559)
            var match = Regex.Match(rawCode.Trim(), @"^(\d{3})-(\d{2})(\d{2})$");

            if (match.Success)
            {
                string xxx = match.Groups[1].Value;
                string yy = match.Groups[2].Value;
                string zz = match.Groups[3].Value;

                // 1. Tevékenység keresése (YY)
                if (_activityMap.TryGetValue(yy, out string? actName))
                {
                    result.ActivityName = actName;
                }

                // 2. Részegység keresése (XXX-ZZ)
                if (_componentMap.TryGetValue($"{xxx}-{zz}", out string? compName))
                {
                    result.ComponentName = compName;
                }

                result.IsSuccess = true;
            }

            return result;
        }
    }
}