using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities; // WorkLog, Project
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Services;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions; // Regex a ? és * kezeléshez
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class ReportViewModel : ViewModelBase
    {
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IWeekAllocationRepository _weekAllocationRepository;
        private readonly ReportExportService _exportService;

        [ObservableProperty]
        private int _selectedYear = DateTime.Now.Year;

        [ObservableProperty]
        private int _selectedMonth = DateTime.Now.Month;

        // Külön listák a UI megjelenítéshez (ha akarod látni a generálás előtt)
        [ObservableProperty]
        private ObservableCollection<ReportRow> _reportRows = new();

        [ObservableProperty]
        private double _totalHours;

        public List<int> Months { get; } = Enumerable.Range(1, 12).ToList();

        public ReportViewModel(
            IWorkLogRepository workLogRepository,
            IProjectRepository projectRepository,
            IWeekAllocationRepository weekAllocationRepository,
            ReportExportService exportService)
        {
            _workLogRepository = workLogRepository;
            _projectRepository = projectRepository;
            _weekAllocationRepository = weekAllocationRepository;
            _exportService = exportService;
        }
        [RelayCommand]
        private void ShowDetails(ReportRow row)
        {
            if (row == null || row.Details.Count == 0) return;

            // Felugró ablak létrehozása
            // Mivel ez UI logika, ideális esetben egy DialogService-t használnánk,
            // de most egyszerűsítve közvetlenül példányosítjuk a View-t.

            var detailWindow = new Views.ReportDetailWindow(row.ProjectName, row.Details);
            detailWindow.ShowDialog();
        }

        [RelayCommand]
        private async Task GenerateReport()
        {
            ReportRows.Clear();

            // 1. Projektek és Szabályok betöltése
            var projects = await _projectRepository.GetAllWithCodesAsync();

            // 2. Heti osztások betöltése a súlyozáshoz
            var allocations = await _weekAllocationRepository.GetByYearAndMonthAsync(SelectedYear, SelectedMonth);
            if (!allocations.Any())
            {
                MessageBox.Show($"Nincs heti beosztás adat erre a hónapra! Importáld a 'het_honap_arany_{SelectedYear}.txt'-t.", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 3. Adatok begyűjtése és normalizálása
            var processedLogs = new List<ProcessedLogDto>();

            foreach (var alloc in allocations)
            {
                var weeklyLogs = await _workLogRepository.GetByYearAndWeekAsync(alloc.Year, alloc.WeekNumber);

                foreach (var log in weeklyLogs)
                {
                    double weightedHours = log.Hours * alloc.Weight;
                    if (weightedHours < 0.001) continue;

                    // ITT A LÉNYEG: Minden egyes logot besorolunk egy "Projektbe" vagy Kategóriába
                    var (categoryName, project) = IdentifyCategoryOrProject(log, projects);

                    processedLogs.Add(new ProcessedLogDto
                    {
                        CategoryName = categoryName,
                        Project = project,
                        Hours = weightedHours,
                        TopicCode = log.TopicCode,
                        SourceLog = log // <--- ÚJ: Eltároljuk az eredetit
                    });
                }
            }

            // 4. Összesítés (GroupBy)
            // Külön kezeljük a "név alapú" csoportokat (Oktatás, Szabadság) és a "Projekt alapúakat"
            var grouped = processedLogs
                .GroupBy(x => x.Project?.Id ?? x.CategoryName.GetHashCode()) // Projekt ID vagy Név hash alapján
                .Select(g => new
                {
                    Project = g.First().Project,
                    CategoryName = g.First().CategoryName, // Ha Project != null, akkor ez a Projekt Neve
                    TotalHours = g.Sum(x => x.Hours),
                    // Ha több témakód tartozik egy projekthez, az elsőt megjelenítjük, vagy összefűzzük?
                    // A képed alapján a Téma-szám (oszlop A) a Projekthez tartozik, nem a Loghoz.
                    DisplayTopicNum = g.First().Project?.TopicNumber ?? ""
                })
                .OrderBy(x => x.Project?.VgnNumber ?? "ZZZZ") // Rendezés VGN szám szerint
                .ToList();

            double sum = 0;
            foreach (var item in grouped)
            {
                var row = new ReportRow
                {
                    TopicNumber = item.Project?.TopicNumber ?? "", // Téma-szám
                    VgnNumber = item.Project?.VgnNumber ?? "",     // VGN Tsz
                    Customer = item.Project?.Customer ?? "",       // Megrendelő
                    ProjectName = item.CategoryName,               // Projekt neve VAGY "Oktatás"
                    TotalHours = Math.Round(item.TotalHours, 1),
                    IsProductive = item.Project != null,          // Ha van projekt, akkor produktív

                    Details = processedLogs
                        .Where(x => (x.Project?.Id == item.Project?.Id) && (x.CategoryName == item.CategoryName))
                        .Select(x => new ReportDetailItem
                        {
                            EmployeeName = x.SourceLog.Employee?.Name ?? "Ismeretlen",
                            Week = x.SourceLog.WeekNumber,
                            Hours = Math.Round(x.Hours, 1),
                            Activity = x.SourceLog.Activity,
                            Description = x.SourceLog.Description
                        })
                        .OrderBy(x => x.EmployeeName).ThenBy(x => x.Week)
                        .ToList()
                };

                // Ha nem projekt (pl. Szabadság), akkor nincs témaszám/vgn
                if (item.Project == null)
                {
                    row.TopicNumber = "";
                    row.VgnNumber = "";
                }

                ReportRows.Add(row);
                sum += item.TotalHours;
            }

            TotalHours = Math.Round(sum, 1);
        }

        // --- AZ "AGY": A besorolási logika ---
        private (string Category, Project? Project) IdentifyCategoryOrProject(WorkLog log, List<Project> projects)
        {
            string activity = log.Activity?.Trim() ?? "";
            string code = log.TopicCode?.Trim() ?? "";

            // 1. Szabály: Tevékenység alapú kivételek (Improduktív)
            if (activity.Equals("Szabadság", StringComparison.OrdinalIgnoreCase))
                return ("Szabadság", null);

            if (activity.Equals("Oktatás", StringComparison.OrdinalIgnoreCase))
                return ("Oktatás", null);

            // 2. Szabály: Projekt keresése kód alapján
            if (!string.IsNullOrEmpty(code))
            {
                // Végigmegyünk az összes projekten, és megnézzük, illeszkedik-e
                foreach (var proj in projects)
                {
                    if (IsProjectMatch(proj, code))
                    {
                        return (proj.Name, proj);
                    }
                }
            }

            // 3. Ha semmi nem illik rá: Operatív / Egyéb
            return ("Operatív jellegű szakmai tevékenység", null);
        }

        private bool IsProjectMatch(Project project, string code)
        {
            bool isIncluded = false;
            bool isExcluded = false;

            foreach (var topicCode in project.TopicCodes)
            {
                // Ellenőrizzük, hogy illeszkedik-e a mintára (pl. 000-5?41)
                if (IsCodePatternMatch(topicCode.CodePattern, code))
                {
                    if (topicCode.IsExclusion)
                        isExcluded = true; // Ez a kód KIVAN tiltva ebből a projektből
                    else
                        isIncluded = true; // Ez a kód BELEILLIK ebbe a projektbe
                }
            }

            // Akkor nyert, ha van "Include" találat, ÉS nincs "Exclude" találat
            return isIncluded && !isExcluded;
        }

        private bool IsCodePatternMatch(string pattern, string code)
        {
            if (string.IsNullOrEmpty(pattern)) return false;

            // Regex konverzió:
            // ? -> . (egyetlen bármilyen karakter)
            // * -> .* (akármennyi bármilyen karakter)
            // A - és egyéb karaktereket escape-elni kell.
            string regexPattern = "^" + Regex.Escape(pattern)
                .Replace("\\?", ".")
                .Replace("\\*", ".*") + "$";

            return Regex.IsMatch(code, regexPattern, RegexOptions.IgnoreCase);
        }

        // Belső DTO a számításhoz
        private class ProcessedLogDto
        {
            public string CategoryName { get; set; } = "";
            public Project? Project { get; set; }
            public double Hours { get; set; }
            public string TopicCode { get; set; } = "";

            // ÚJ: Hivatkozás az eredeti adatra a részletekhez
            public WorkLog SourceLog { get; set; } = new();
        }

        [RelayCommand]
        private async Task ExportToExcel()
        {
            if (ReportRows.Count == 0) { MessageBox.Show("Generálj előbb!"); return; }

            var dialog = new SaveFileDialog
            {
                Filter = "Excel fájl (*.xlsx)|*.xlsx",
                FileName = $"Riport_{SelectedYear}_{SelectedMonth}.xlsx"
            };

            if (dialog.ShowDialog() == true)
            {
                await _exportService.ExportMonthlyReportAsync(
                    dialog.FileName, SelectedYear, SelectedMonth, ReportRows.ToList());

                MessageBox.Show("Mentés kész!");
            }
        }
    }
}