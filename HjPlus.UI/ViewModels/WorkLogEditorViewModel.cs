using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class WorkLogEditorViewModel : ViewModelBase
    {
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IEmployeeRepository _employeeRepository;

        // --- SZŰRŐK ---
        [ObservableProperty]
        private int _filterYear = DateTime.Now.Year;

        [ObservableProperty]
        private int? _filterWeek; // Nullable: ha üres, minden hetet mutat

        [ObservableProperty]
        private Employee? _filterEmployee; // Nullable: ha üres, mindenki

        public ObservableCollection<Employee> Employees { get; } = new();

        // --- ADATOK ---
        [ObservableProperty]
        private ObservableCollection<WorkLog> _logs = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsLogSelected))]
        private WorkLog? _selectedLog;

        public bool IsLogSelected => SelectedLog != null;

        public WorkLogEditorViewModel(IWorkLogRepository workLogRepository, IEmployeeRepository employeeRepository)
        {
            _workLogRepository = workLogRepository;
            _employeeRepository = employeeRepository;

            // Alapadatok betöltése (Dolgozók listája a szűrőhöz)
            _ = LoadEmployees();
        }

        private async Task LoadEmployees()
        {
            var emps = await _employeeRepository.GetAllActiveAsync();
            Employees.Clear();
            // Egy "Összes" opciót is hozzáadhatnánk, de a ComboBox null értéke is megteszi (X gomb)
            foreach (var e in emps) Employees.Add(e);
        }

        [RelayCommand]
        private async Task Search()
        {
            var results = await _workLogRepository.GetFilteredAsync(FilterYear, FilterWeek, FilterEmployee?.Id);

            Logs.Clear();
            foreach (var log in results)
            {
                Logs.Add(log);
            }
        }

       
        [RelayCommand]
        private async Task SaveChanges(WorkLog? log) // <-- JAVÍTÁS: Paramétert fogad
        {
            // Ha a gombbal hívták, akkor a 'log' nem null.
            // Ha valamiért mégis null, megpróbáljuk a kiválasztott elemet (SelectedLog) használni fallback-ként.
            var targetLog = log ?? SelectedLog;

            if (targetLog != null)
            {
                try
                {
                    // Biztosítjuk, hogy a módosítás dátuma frissüljön (ha van ilyen mező),
                    // és explicit módon jelezzük az adatbázisnak a változást.
                    await _workLogRepository.UpdateAsync(targetLog);

                    // Opcionális: Egy kis visszajelzés a UI-n, hogy "tényleg történt valami"
                    // De mivel soronként mentünk, a Messagebox zavaró lenne. 
                    // Ha nem dob hibát, akkor sikerült.
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hiba a mentéskor: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        [RelayCommand]
        private async Task DeleteLog(WorkLog log)
        {
            if (log == null) return;

            if (MessageBox.Show("Biztosan törlöd ezt a bejegyzést?", "Törlés", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                await _workLogRepository.DeleteAsync(log);
                Logs.Remove(log);
            }
        }
    }
}