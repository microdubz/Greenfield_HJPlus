using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HjPlus.Core.Entities;
using HjPlus.Core.Enums;
using HjPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HjPlus.Infrastructure.Services
{
    public class LegacyDataSeeder
    {
        private readonly AppDbContext _context;

        public LegacyDataSeeder(AppDbContext context)
        {
            _context = context;
        }

        public async Task SeedEmployeesAsync(string txtFilePath)
        {
            if (!File.Exists(txtFilePath)) return;

            var lines = await File.ReadAllLinesAsync(txtFilePath);

            // Formátum: Név|Dátum|Státusz
            // Pl.: Kiss András|2023.01.01|TELJES

            foreach (var line in lines)
            {
                var parts = line.Split('|');
                if (parts.Length < 3) continue;

                string name = parts[0].Trim();
                if (!DateTime.TryParse(parts[1], out DateTime date)) continue;
                string statusStr = parts[2].Trim();

                // 1. Keressük meg vagy hozzuk létre a dolgozót
                var employee = await _context.Employees
                    .Include(e => e.StatusHistory)
                    .FirstOrDefaultAsync(e => e.Name == name);

                if (employee == null)
                {
                    employee = new Employee { Name = name };
                    _context.Employees.Add(employee);
                    await _context.SaveChangesAsync(); // Kell az ID miatt
                }

                // 2. Státusz konverzió (EnumToDisplayNameConverter logika alapján)
                EmploymentType status = statusStr switch
                {
                    "TELJES" => EmploymentType.FullTime,
                    "RESZ_60" => EmploymentType.PartTime60,
                    "RESZ_50" => EmploymentType.PartTime50,
                    "EGYENI" => EmploymentType.Individual,
                    "FIZETESNELKULI" => EmploymentType.UnpaidLeave,
                    "KILEPETT" => EmploymentType.Terminated,
                    _ => EmploymentType.FullTime // Fallback
                };

                // 3. Státusz előzmény mentése (csak ha még nincs ilyen dátummal)
                if (!employee.StatusHistory.Any(h => h.StartDate == date && h.Status == status))
                {
                    _context.EmployeeStatusHistories.Add(new EmployeeStatusHistory
                    {
                        EmployeeId = employee.Id,
                        StartDate = date,
                        Status = status
                    });
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task SeedOvertimeAsync(string txtFilePath)
        {
            if (!File.Exists(txtFilePath)) return;

            var lines = await File.ReadAllLinesAsync(txtFilePath);
            // Formátum: Név|Dátum|Óra

            foreach (var line in lines)
            {
                var parts = line.Split('|');
                if (parts.Length < 3) continue;

                string name = parts[0].Trim();
                if (!DateTime.TryParse(parts[1], out DateTime date)) continue;
                if (!int.TryParse(parts[2], out int hours)) continue;

                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Name == name);
                if (employee != null)
                {
                    _context.OvertimeRecords.Add(new OvertimeRecord
                    {
                        EmployeeId = employee.Id,
                        Date = date,
                        Hours = hours
                    });
                }
            }
            await _context.SaveChangesAsync();
        }

        public async Task SeedProjectsAsync(string txtFilePath)
        {
            if (!File.Exists(txtFilePath)) return;

            var lines = await File.ReadAllLinesAsync(txtFilePath);
            // Formátum (Tabulátorral tagolt):
            // Téma-szám | VGN Tsz | Megrendelő | ProjektNev | Status | KapcsolódóKod1 | KapcsolódóKod2 | NemKapcsolódóKod1 | NemKapcsolódóKod2 | Megjegyzés

            foreach (var line in lines.Skip(1)) // Az első sor a fejléc, kihagyjuk
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var parts = line.Split('\t');
                if (parts.Length < 4) continue;

                string projektNev = parts[3].Trim();

                // Megnézzük, létezik-e már a projekt
                var project = await _context.Projects
                    .Include(p => p.TopicCodes)
                    .FirstOrDefaultAsync(p => p.Name == projektNev);

                if (project == null)
                {
                    project = new Project
                    {
                        TopicNumber = parts[0].Trim(),
                        VgnNumber = parts[1].Trim(),
                        Customer = parts[2].Trim(),
                        Name = projektNev,
                        Status = parts.Length > 4 ? parts[4].Trim() : ""
                    };
                    _context.Projects.Add(project);
                    await _context.SaveChangesAsync(); // Kell az ID a kódokhoz
                }

                // Témakód minták hozzáadása (KapcsolódóKodok: index 5, 6)
                // Figyeljük meg: a legacy kódban a 5. és 6. oszlop a "Kapcsolódó", a 7. és 8. a "Kizáró" (NemKapcsolódó)

                await AddTopicCodeAsync(project, parts, 5, false); // Kapcsolódó 1
                await AddTopicCodeAsync(project, parts, 6, false); // Kapcsolódó 2
                await AddTopicCodeAsync(project, parts, 7, true);  // Kizáró 1
                await AddTopicCodeAsync(project, parts, 8, true);  // Kizáró 2
            }

            await _context.SaveChangesAsync();
        }

        private async Task AddTopicCodeAsync(Project project, string[] parts, int index, bool isExclusion)
        {
            if (parts.Length > index && !string.IsNullOrWhiteSpace(parts[index]))
            {
                string code = parts[index].Trim();
                if (!project.TopicCodes.Any(tc => tc.CodePattern == code && tc.IsExclusion == isExclusion))
                {
                    _context.ProjectTopicCodes.Add(new ProjectTopicCode
                    {
                        ProjectId = project.Id,
                        CodePattern = code,
                        IsExclusion = isExclusion
                    });
                }
            }
        }
        public async Task SeedWeekAllocationsAsync(string txtFilePath)
        {
            if (!File.Exists(txtFilePath)) return;

            // Évszám kinyerése a fájlnévből (pl. het_honap_arany_2024.txt)
            var fileName = Path.GetFileNameWithoutExtension(txtFilePath);
            var parts = fileName.Split('_');
            if (!int.TryParse(parts.Last(), out int year))
            {
                // Ha nem sikerül, próbáljuk meg a fájl tartalmából vagy dobjunk hibát
                throw new Exception("Nem sikerült kinyerni az évet a fájlnévből! Formátum: *_ÉV.txt");
            }

            // Töröljük a korábbi adatokat erre az évre, hogy ne duplikáljunk
            var existing = await _context.WeekAllocations.Where(w => w.Year == year).ToListAsync();
            _context.WeekAllocations.RemoveRange(existing);
            await _context.SaveChangesAsync();

            var lines = await File.ReadAllLinesAsync(txtFilePath);
            var allocations = new System.Collections.Generic.List<WeekAllocation>();

            // Hónap név konverzióhoz
            var huCulture = new System.Globalization.CultureInfo("hu-HU");
            var monthMap = new System.Collections.Generic.Dictionary<string, int>();
            for (int i = 1; i <= 12; i++)
            {
                monthMap[huCulture.DateTimeFormat.GetMonthName(i).ToLower()] = i;
                // A legacy fájlban nagybetűvel lehetnek, ezért lowercase-t használunk a map-ben
            }

            foreach (var line in lines)
            {
                // Formátum: Hónap (TAB) Hét (TAB) Súly% (TAB) Munkanap
                // Pl.: Január	1	20%	1

                var p = line.Split('\t');
                if (p.Length < 3) continue;

                string monthName = p[0].Trim().ToLower();
                if (!monthMap.ContainsKey(monthName)) continue;

                if (int.TryParse(p[1], out int week) &&
                    double.TryParse(p[2].Replace("%", "").Trim(), out double weightPercent))
                {
                    int workDays = 0;
                    if (p.Length > 3) int.TryParse(p[3], out workDays);

                    allocations.Add(new WeekAllocation
                    {
                        Year = year,
                        Month = monthMap[monthName],
                        WeekNumber = week,
                        Weight = weightPercent / 100.0, // 20% -> 0.2
                        WorkDays = workDays
                    });
                }
            }

            await _context.WeekAllocations.AddRangeAsync(allocations);
            await _context.SaveChangesAsync();
        }
        // Módosított visszatérési típus: Task -> Task<int>
        public async Task<int> SeedTopicCodesAsync(string filePath)
        {
            if (!File.Exists(filePath)) return 0;

            // 1. Licenc beállítása (biztonság kedvéért)
           
            int count = 0;

            using (var package = new OfficeOpenXml.ExcelPackage(new FileInfo(filePath)))
            {
                // Ellenőrizzük, van-e munkalap
                if (package.Workbook.Worksheets.Count == 0) return 0;

                var ws = package.Workbook.Worksheets[0];

                // Ha üres a munkalap, kilépünk
                if (ws.Dimension == null) return 0;

                int startRow = 5; // A te specifikációd szerint
                int endRow = ws.Dimension.End.Row; // A táblázat legutolsó sora

                // Betöltjük a meglévőket a gyors ellenőrzéshez
                var existingActivities = await _context.ActivityDefinitions.ToListAsync();
                var existingComponents = await _context.ProjectComponents.ToListAsync();

                // 2. FOR ciklus a végéig (biztonságosabb, mint a while)
                for (int row = startRow; row <= endRow; row++)
                {
                    // --- A, B, C Oszlopok: PROJEKT RÉSZEGYSÉGEK ---
                    string projName = ws.Cells[row, 1].Text?.Trim(); // A
                    string xxx = ws.Cells[row, 2].Text?.Trim();      // B
                    string zz = ws.Cells[row, 3].Text?.Trim();       // C

                    // Csak akkor mentjük, ha mindhárom adat megvan
                    if (!string.IsNullOrEmpty(projName) && !string.IsNullOrEmpty(xxx) && !string.IsNullOrEmpty(zz))
                    {
                        if (!existingComponents.Any(c => c.Prefix == xxx && c.Suffix == zz))
                        {
                            var newComp = new ProjectComponent { Prefix = xxx, Suffix = zz, Name = projName };
                            _context.ProjectComponents.Add(newComp);
                            existingComponents.Add(newComp); // Hozzáadjuk a helyi cache-hez, hogy a fájlon belüli duplákat is szűrjük
                            count++;
                        }
                    }

                    // --- E, F Oszlopok: TEVÉKENYSÉGEK ---
                    string yy = ws.Cells[row, 5].Text?.Trim();       // E
                    string actName = ws.Cells[row, 6].Text?.Trim();  // F

                    if (!string.IsNullOrEmpty(yy) && !string.IsNullOrEmpty(actName))
                    {
                        if (!existingActivities.Any(a => a.Code == yy))
                        {
                            var newAct = new ActivityDefinition { Code = yy, Name = actName, Group = "Villamos" };
                            _context.ActivityDefinitions.Add(newAct);
                            existingActivities.Add(newAct);
                            count++;
                        }
                    }
                }

                if (count > 0)
                {
                    await _context.SaveChangesAsync();
                }
            }

            return count;
        }
    }
}