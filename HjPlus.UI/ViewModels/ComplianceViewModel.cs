using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.DomainServices;
using HjPlus.Core.DTOs;
using HjPlus.Core.Interfaces;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class ComplianceViewModel : ViewModelBase
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IWeekAllocationRepository _weekAllocationRepository;
        private readonly ComplianceCalculatorService _complianceService;

        [ObservableProperty]
        private int _selectedYear = DateTime.Now.Year;

        [ObservableProperty]
        private int _selectedMonth = DateTime.Now.Month;

        [ObservableProperty]
        private ObservableCollection<EmployeeComplianceDto> _complianceIssues = new();

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private string _statusMessage = "";

        public System.Collections.Generic.List<int> Months { get; } = Enumerable.Range(1, 12).ToList();

        public ComplianceViewModel(
            IEmployeeRepository employeeRepository,
            IWorkLogRepository workLogRepository,
            IWeekAllocationRepository weekAllocationRepository,
            ComplianceCalculatorService complianceService)
        {
            _employeeRepository = employeeRepository;
            _workLogRepository = workLogRepository;
            _weekAllocationRepository = weekAllocationRepository;
            _complianceService = complianceService;
        }

        [RelayCommand]
        private async Task CheckCompliance()
        {
            IsBusy = true;
            ComplianceIssues.Clear();
            StatusMessage = "Ellenőrzés folyamatban...";

            try
            {
                // JAVÍTÁS: A teljes évet kérjük le (GetByYearAsync), nem csak a hónapot!
                // Így a Service látni fogja a hónaphatárokon átnyúló hetek másik felét is.
                var yearAllocations = await _weekAllocationRepository.GetByYearAsync(SelectedYear);

                if (!yearAllocations.Any())
                {
                    StatusMessage = $"HIBA: Nincs heti beosztás (naptár) a {SelectedYear} évre!";
                    return;
                }

                var employees = await _employeeRepository.GetAllActiveAsync();
                int issuesFound = 0;

                foreach (var emp in employees)
                {
                    var logs = await _workLogRepository.GetByEmployeeAsync(emp.Id);

                    // JAVÍTÁS: Átadjuk a teljes évi adatokat és a kiválasztott hónapot
                    var result = _complianceService.CheckEmployee(emp, yearAllocations, SelectedMonth, logs);

                    if (!result.IsCompliant)
                    {
                        ComplianceIssues.Add(result);
                        issuesFound++;
                    }
                }

                StatusMessage = issuesFound == 0
                    ? "Minden rendben! Nincs hiányzás a lezárt heteken."
                    : $"{issuesFound} dolgozónál találtam eltérést.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Hiba: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}