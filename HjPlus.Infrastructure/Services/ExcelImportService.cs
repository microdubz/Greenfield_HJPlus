using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using OfficeOpenXml;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;

namespace HjPlus.Infrastructure.Services
{
    public class ExcelImportService : IExcelImportService
    {
        public ExcelImportService()
        {
            // EPPlus 8+ Licenc beállítása (ingyenes verzió)
            // KORÁBBAN: ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            // MOSTANTÓL:
            ExcelPackage.License.SetNonCommercialPersonal("<Your Name>");
        }

        public async Task<List<WorkLog>> ParseWeeklyReportAsync(string filePath, int year, int weekNumber, int employeeId)
        {
            var workLogs = new List<WorkLog>();
            var fileInfo = new FileInfo(filePath);

            if (!fileInfo.Exists)
            {
                throw new FileNotFoundException($"A fájl nem található: {filePath}");
            }

            // A Task.Run biztosítja, hogy a fájl IO ne fagyassza le a UI-t
            await Task.Run(() =>
            {
                using (var package = new ExcelPackage(fileInfo))
                {
                    var worksheet = package.Workbook.Worksheets[0]; // Első munkalap
                    if (worksheet == null) return;

                    // A legacy kód a 3. sortól a 12. sorig olvasott
                    for (int row = 3; row <= 12; row++)
                    {
                        // 2. oszlop: Óraszám (B)
                        var hoursCell = worksheet.Cells[row, 2].Value;
                        if (hoursCell == null || !double.TryParse(hoursCell.ToString(), out double hours) || hours == 0)
                            continue;

                        // Adatok kiolvasása biztonságosan
                        string activity = worksheet.Cells[row, 3].Text?.Trim() ?? string.Empty; // C oszlop
                        string topicCode = worksheet.Cells[row, 4].Text?.Trim() ?? string.Empty; // D oszlop
                        string description = worksheet.Cells[row, 5].Text?.Trim() ?? string.Empty; // E oszlop

                        var log = new WorkLog
                        {
                            EmployeeId = employeeId,
                            Year = year,
                            WeekNumber = weekNumber,
                            // A pontos dátumot majd a Core-ban lévő segéddel finomíthatjuk
                            Date = DateTime.Now,
                            Hours = hours,
                            Activity = activity,
                            TopicCode = topicCode,
                            Description = description
                        };

                        workLogs.Add(log);
                    }
                }
            });

            return workLogs;
        }

        // ... a class belsejében, a másik metódus után ...

        public async Task<List<WorkLog>> ParseMassiveHistoryAsync(string filePath, Dictionary<string, int> employeeMap)
        {
            var workLogs = new List<WorkLog>();
            var fileInfo = new FileInfo(filePath);

            if (!fileInfo.Exists)
                throw new FileNotFoundException($"A fájl nem található: {filePath}");

            await Task.Run(() =>
            {
                using (var package = new ExcelPackage(fileInfo))
                {
                    // Feltételezzük, hogy az első munkalapon vannak az adatok
                    var worksheet = package.Workbook.Worksheets[0];
                    if (worksheet == null || worksheet.Dimension == null) return;

                    int rowCount = worksheet.Dimension.Rows;

                    // Feltételezzük, hogy az 1. sor a fejléc, a 2.-tól jönnek az adatok
                    for (int row = 2; row <= rowCount; row++)
                    {
                        // A oszlop: Név
                        string name = worksheet.Cells[row, 1].Text?.Trim();
                        if (string.IsNullOrEmpty(name)) continue;

                        // Ellenőrizzük, hogy a név létezik-e az adatbázisunkban (a map alapján)
                        if (!employeeMap.TryGetValue(name, out int employeeId))
                        {
                            // Ha a név nincs a rendszerben, ezt a sort kihagyjuk
                            // (Vagy később logolhatjuk a kimaradtakat)
                            continue;
                        }

                        // B: Év, C: Hét, D: Óraszám
                        if (!int.TryParse(worksheet.Cells[row, 2].Text, out int year)) continue;
                        if (!int.TryParse(worksheet.Cells[row, 3].Text, out int week)) continue;

                        // Óraszám konverzió (figyeljünk a tizedes vesszőre/pontra)
                        string hoursText = worksheet.Cells[row, 4].Text;
                        if (!double.TryParse(hoursText, out double hours) && !double.TryParse(hoursText.Replace(".", ","), out hours)) continue;

                        // E: Tevékenység, F: Témakód, G: Leírás, I: Megjegyzés
                        string activity = worksheet.Cells[row, 5].Text?.Trim() ?? "";
                        string topicCode = worksheet.Cells[row, 6].Text?.Trim() ?? "";
                        string description = worksheet.Cells[row, 7].Text?.Trim() ?? "";
                        string note = worksheet.Cells[row, 9].Text?.Trim() ?? ""; // I oszlop az a 9.

                        // WorkLog létrehozása
                        var log = new WorkLog
                        {
                            EmployeeId = employeeId,
                            Year = year,
                            WeekNumber = week,
                            Date = DateTime.Now, // Placeholder, a Core logika majd kezeli év/hét alapján
                            Hours = hours,
                            Activity = activity,
                            TopicCode = topicCode,
                            Description = description
                            // Ha a WorkLog entitásban nincs Note mező, hozzáfűzzük a leíráshoz
                            // Description = string.IsNullOrWhiteSpace(note) ? description : $"{description} ({note})"
                        };

                        workLogs.Add(log);
                    }
                }
            });

            return workLogs;
        }
    }
}