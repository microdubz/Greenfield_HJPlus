using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class JelentesekViewModel : ViewModelBase
    {
        private readonly IExcelImportService _excelService;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IWorkLogRepository _workLogRepository;

        [ObservableProperty]
        private int _selectedYear = DateTime.Now.Year;

        [ObservableProperty]
        private int _selectedWeek = System.Globalization.ISOWeek.GetWeekOfYear(DateTime.Now);

        [ObservableProperty]
        private ObservableCollection<WorkLog> _previewLogs = new();

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private string _statusMessage = "Készen áll";

        public JelentesekViewModel(
            IExcelImportService excelService,
            IEmployeeRepository employeeRepository,
            IWorkLogRepository workLogRepository)
        {
            _excelService = excelService;
            _employeeRepository = employeeRepository;
            _workLogRepository = workLogRepository;
        }

        [RelayCommand]
      
        private async Task ImportFiles()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Excel fájlok (*.xlsx;*.xlsm)|*.xlsx;*.xlsm",
                Multiselect = true,
                Title = "Jelentések betöltése"
            };

            if (dialog.ShowDialog() == true)
            {
                IsBusy = true;
                PreviewLogs.Clear();
                int successCount = 0;
                int failCount = 0;

                try
                {
                    // HIÁNYZÓ SOR PÓTLÁSA: Lekérjük az összes dolgozót (a kilépetteket is!)
                    var allEmployees = await _employeeRepository.GetAllAsync();

                    foreach (var filePath in dialog.FileNames)
                    {
                        var fileName = Path.GetFileNameWithoutExtension(filePath);
                        var parts = fileName.Split('_');

                        // 1. Év és Hét kinyerése a fájlnévből
                        int targetYear = SelectedYear;
                        int targetWeek = SelectedWeek;

                        if (parts.Length >= 3)
                        {
                            // Próbáljuk a fájlnév végét: HJ_Név_Év_Hét
                            if (int.TryParse(parts[parts.Length - 1], out int w) &&
                                int.TryParse(parts[parts.Length - 2], out int y))
                            {
                                targetYear = y;
                                targetWeek = w;
                            }
                        }

                        // 2. Dolgozó keresése a listában
                        string? employeeName = null;
                        foreach (var emp in allEmployees)
                        {
                            if (fileName.Contains(emp.Name, StringComparison.OrdinalIgnoreCase))
                            {
                                employeeName = emp.Name;
                                break;
                            }
                        }

                        if (employeeName == null)
                        {
                            StatusMessage = $"Hiba: Ismeretlen dolgozó ({fileName})";
                            failCount++;
                            continue;
                        }

                        // Megkeressük az objektumot a memóriában lévő listából
                        var employee = allEmployees.First(e => e.Name == employeeName);

                        // --- 3. DUPLIKÁCIÓ ELLENŐRZÉS ---

                        bool exists = await _workLogRepository.HasLogsForWeekAsync(employee.Id, targetYear, targetWeek);

                        if (exists)
                        {
                            var result = MessageBox.Show(
                                $"FIGYELEM: '{employee.Name}' dolgozónak a {targetYear}/{targetWeek}. héten már vannak adatai!\n\n" +
                                "Szeretnéd FELÜLÍRNI (a régiek törlése, újak betöltése)?\n" +
                                "Igen = Felülírás\nNem = Kihagyás (marad a régi)",
                                "Adatütközés észlelve",
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Warning);

                            if (result == MessageBoxResult.No)
                            {
                                StatusMessage = $"Kihagyva: {fileName} (már létezik)";
                                continue;
                            }
                            else
                            {
                                await _workLogRepository.DeleteLogsForWeekAsync(employee.Id, targetYear, targetWeek);
                            }
                        }

                        // --- 4. BEOLVASÁS ÉS MENTÉS ---

                        var logs = await _excelService.ParseWeeklyReportAsync(filePath, targetYear, targetWeek, employee.Id);

                        if (logs.Any())
                        {
                            await _workLogRepository.AddRangeAsync(logs);

                            foreach (var log in logs)
                            {
                                log.Employee = employee;
                                PreviewLogs.Add(log);
                            }
                            successCount++;
                        }
                        else
                        {
                            failCount++;
                        }
                    }

                    StatusMessage = $"Kész! Sikeres: {successCount}, Sikertelen/Üres: {failCount}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hiba: {ex.Message}");
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        [RelayCommand]
        private async Task LoadHistory()
        {
            // Betölti a kiválasztott hét adatait az adatbázisból (ellenőrzéshez)
            IsBusy = true;
            var logs = await _workLogRepository.GetByYearAndWeekAsync(SelectedYear, SelectedWeek);
            PreviewLogs.Clear();
            foreach (var log in logs) PreviewLogs.Add(log);
            IsBusy = false;
            StatusMessage = $"{logs.Count} sor betöltve az adatbázisból.";
        }
    }
}