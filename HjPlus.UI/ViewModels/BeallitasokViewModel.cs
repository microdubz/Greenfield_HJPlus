using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Services;
using Microsoft.Win32;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class BeallitasokViewModel : ViewModelBase
    {
        private readonly LegacyDataSeeder _dataSeeder;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IExcelImportService _excelService;

        // Fájl elérési utak
        private string _employeesFilePath = string.Empty;
        private string _projectsFilePath = string.Empty;
        public string ProjectsFilePath
        {
            get => _projectsFilePath;
            set => SetProperty(ref _projectsFilePath, value);
        }
        public string EmployeesFilePath
        {
            get => _employeesFilePath;
            set => SetProperty(ref _employeesFilePath, value);
        }

        private string _overtimeFilePath = string.Empty;
        public string OvertimeFilePath
        {
            get => _overtimeFilePath;
            set => SetProperty(ref _overtimeFilePath, value);
        }

        private bool _isImporting;
        public bool IsImporting
        {
            get => _isImporting;
            set => SetProperty(ref _isImporting, value);
        }
        private string _weekAllocFilePath = string.Empty;
        public string WeekAllocFilePath
        {
            get => _weekAllocFilePath;
            set => SetProperty(ref _weekAllocFilePath, value);
        }
        [ObservableProperty]
        private string _topicCodesFilePath = string.Empty;

        public IRelayCommand BrowseTopicCodesFileCommand { get; }

        // Parancsok
        public IRelayCommand BrowseEmployeesFileCommand { get; }
        public IRelayCommand BrowseOvertimeFileCommand { get; }
        public IAsyncRelayCommand ImportDataCommand { get; }
        public IAsyncRelayCommand ImportMassiveDataCommand { get; }
        public IRelayCommand BrowseProjectsFileCommand { get; }
        public IRelayCommand BrowseWeekAllocFileCommand { get; }

        public BeallitasokViewModel(
            LegacyDataSeeder dataSeeder,
            IEmployeeRepository employeeRepository,
            IWorkLogRepository workLogRepository,
            IExcelImportService excelService)
        {
            _dataSeeder = dataSeeder;
            _employeeRepository = employeeRepository;
            _workLogRepository = workLogRepository;
            _excelService = excelService;

            BrowseEmployeesFileCommand = new RelayCommand(BrowseEmployeesFile);
            BrowseOvertimeFileCommand = new RelayCommand(BrowseOvertimeFile);
            ImportDataCommand = new AsyncRelayCommand(ImportData);
            ImportMassiveDataCommand = new AsyncRelayCommand(ImportMassiveData);
            BrowseWeekAllocFileCommand = new RelayCommand(BrowseWeekAllocFile);
            BrowseProjectsFileCommand = new RelayCommand(BrowseProjectsFile);
            BrowseTopicCodesFileCommand = new RelayCommand(BrowseTopicCodesFile);
        }

        private void BrowseEmployeesFile()
        {
            var dialog = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*" };
            if (dialog.ShowDialog() == true)
            {
                EmployeesFilePath = dialog.FileName;
            }
        }
        private void BrowseTopicCodesFile()
        {
            var dialog = new OpenFileDialog { Filter = "Excel files (*.xlsx)|*.xlsx|All files (*.*)|*.*" };
            if (dialog.ShowDialog() == true)
            {
                TopicCodesFilePath = dialog.FileName;
            }
        }

        private void BrowseWeekAllocFile()
        {
            var dialog = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*" };
            if (dialog.ShowDialog() == true) WeekAllocFilePath = dialog.FileName;
        }

        private void BrowseOvertimeFile()
        {
            var dialog = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*" };
            if (dialog.ShowDialog() == true)
            {
                OvertimeFilePath = dialog.FileName;
            }
        }
        private void BrowseProjectsFile()
        {
            var dialog = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*" };
            if (dialog.ShowDialog() == true)
            {
                ProjectsFilePath = dialog.FileName;
            }
        }
        private async Task ImportData()
        {
            if (IsImporting) return;

            IsImporting = true;

            int topicCount = 0;
            try
            {
                if (!string.IsNullOrEmpty(EmployeesFilePath))
                {
                    await _dataSeeder.SeedEmployeesAsync(EmployeesFilePath);
                }

                if (!string.IsNullOrEmpty(OvertimeFilePath))
                {
                    await _dataSeeder.SeedOvertimeAsync(OvertimeFilePath);
                }
                if (!string.IsNullOrEmpty(ProjectsFilePath))
                {
                    await _dataSeeder.SeedProjectsAsync(ProjectsFilePath);
                }
                if (!string.IsNullOrEmpty(WeekAllocFilePath))
                {
                    await _dataSeeder.SeedWeekAllocationsAsync(WeekAllocFilePath);
                }
                if (!string.IsNullOrEmpty(TopicCodesFilePath))
                {
                    // Itt kapjuk vissza a darabszámot
                    topicCount = await _dataSeeder.SeedTopicCodesAsync(TopicCodesFilePath);
                }
                string msg = "Sikeres adatimportálás!";
                if (topicCount > 0) msg += $"\n\nBetöltve {topicCount} db új témakód/részegység definíció.";
                else if (!string.IsNullOrEmpty(TopicCodesFilePath)) msg += "\n\nFIGYELEM: A Témakód fájlból 0 sort sikerült beolvasni. Ellenőrizd a formátumot (XLSX) és hogy az 5. sorban kezdődnek-e az adatok!";
                MessageBox.Show(msg, "Kész", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Hiba történt az importálás során: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsImporting = false;
            }
        }
        private async Task ImportMassiveData()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Excel fájlok (*.xlsx,*.xlsm)|*.xlsx;*.xlsm",
                Title = "Teljes történeti adatbázis importálása"
            };

            if (dialog.ShowDialog() == true)
            {
                IsImporting = true;
                try
                {
                    // 1. Lekérjük az összes dolgozót, hogy tudjuk a neveket ID-ra fordítani
                    var employees = await _employeeRepository.GetAllAsync();

                    // Név -> ID térkép készítése (Case insensitive kulcsokkal a biztonság kedvéért)
                    var employeeMap = employees.ToDictionary(e => e.Name, e => e.Id, StringComparer.OrdinalIgnoreCase);
                    // 2. Beolvasás a Service segítségével
                    var logs = await _excelService.ParseMassiveHistoryAsync(dialog.FileName, employeeMap);

                    if (logs.Count > 0)
                    {
                        // 3. Mentés az adatbázisba (Ez eltarthat egy darabig)
                        await _workLogRepository.AddRangeAsync(logs);

                        MessageBox.Show($"Sikeres importálás!\n{logs.Count} rekord került az adatbázisba.", "Kész", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Nem sikerült adatokat beolvasni, vagy a nevek nem egyeznek a rendszerben lévőkkel.", "Figyelem", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show($"Kritikus hiba: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsImporting = false;
                }
            }
        }
    }
}