using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Collections.Generic;
using System.Drawing; // Ha nem találja, add hozzá a System.Drawing.Common NuGet csomagot, vagy használd a Color.FromRgb-t
using System.IO;
using System.Threading.Tasks;
using HjPlus.Core.Entities;

namespace HjPlus.Infrastructure.Services
{
    // Egy egyszerű DTO (Data Transfer Object) a riport soraihoz
    public class ReportRow
    {
        public string ProjectName { get; set; } = string.Empty;
        public string TopicNumber { get; set; } = string.Empty;
        public string VgnNumber { get; set; } = string.Empty;
        public string Customer { get; set; } = string.Empty;
        public double TotalHours { get; set; }
        public bool IsProductive { get; set; }

        //A részletező lista
        public List<ReportDetailItem> Details { get; set; } = new();
    }
    public class ReportDetailItem
    {
        public string EmployeeName { get; set; } = string.Empty;
        public int Week { get; set; }
        public double Hours { get; set; } // A súlyozott óra
        public string Activity { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
    public class ReportExportService
    {
        public ReportExportService()
        {
            ExcelPackage.License.SetNonCommercialPersonal("<Your Name>");
        }

        public async Task ExportMonthlyReportAsync(string filePath, int year, int month, List<ReportRow> rows)
        {
            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Exists) fileInfo.Delete();

            using (var package = new ExcelPackage(fileInfo))
            {
                var ws = package.Workbook.Worksheets.Add("Riport");
                string monthName = new DateTime(year, month, 1).ToString("MMMM", new System.Globalization.CultureInfo("hu-HU"));

                // --- FEJLÉC ---
                ws.Cells["A1"].Value = $"{year} {monthName} - Jármű- és technológiafejlesztés";
                ws.Cells["A1:E1"].Merge = true;
                ws.Cells["A1"].Style.Font.Size = 14;
                ws.Cells["A1"].Style.Font.Bold = true;
                ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.LightBlue);

                int currentRow = 2;

                // --- 1. IMPRODUKTÍV IDŐK ---
                var improductive = rows.Where(r => !r.IsProductive).OrderBy(r => r.ProjectName).ToList();

                ws.Cells[currentRow, 1].Value = "Improduktív idők";
                ws.Cells[currentRow, 1].Style.Font.Bold = true;
                ws.Cells[currentRow, 1, currentRow, 4].Merge = true; // Összevonjuk A-D-ig
                ws.Cells[currentRow, 1, currentRow, 5].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[currentRow, 1, currentRow, 5].Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                ws.Cells[currentRow, 5].Value = "óra";
                ws.Cells[currentRow, 5].Style.Font.Bold = true;
                currentRow++;

                foreach (var item in improductive)
                {
                    ws.Cells[currentRow, 4].Value = item.ProjectName; // A név a D oszlopba kerül (a képed alapján)
                    ws.Cells[currentRow, 5].Value = item.TotalHours;
                    currentRow++;
                }

                // Üres sor elválasztónak? A képen nincs, de jól néz ki. Most hagyjuk ki.

                // --- 2. PRODUKTÍV IDŐK ---
                var productive = rows.Where(r => r.IsProductive).OrderBy(r => r.VgnNumber).ToList();

                ws.Cells[currentRow, 1].Value = "Produktív idők";
                ws.Cells[currentRow, 1].Style.Font.Bold = true;
                ws.Cells[currentRow, 1, currentRow, 4].Merge = true;
                ws.Cells[currentRow, 1, currentRow, 5].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[currentRow, 1, currentRow, 5].Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                currentRow++;

                foreach (var item in productive)
                {
                    ws.Cells[currentRow, 1].Value = item.TopicNumber; // A: Téma
                    ws.Cells[currentRow, 2].Value = item.VgnNumber;   // B: VGN
                    ws.Cells[currentRow, 3].Value = item.Customer;    // C: Megrendelő
                    ws.Cells[currentRow, 4].Value = item.ProjectName; // D: Projekt neve
                    ws.Cells[currentRow, 5].Value = item.TotalHours;  // E: Óra
                    currentRow++;
                }

                // Formázás
                ws.Cells[1, 1, currentRow, 5].AutoFitColumns();

                await package.SaveAsync();
            }
        }
    }
}