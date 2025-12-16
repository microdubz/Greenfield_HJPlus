using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.DomainServices; // A kalkulátorhoz
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media; // Színekhez (Brushes)

namespace HjPlus.UI.ViewModels
{
    public partial class DashboardViewModel : ViewModelBase
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IWeekAllocationRepository _weekAllocationRepository;
        private readonly WorkTimeCalculatorService _calculatorService;

        // --- STATISZTIKÁK ---
        [ObservableProperty]
        private int _totalActiveEmployees;

        [ObservableProperty]
        private double _totalExpectedHours; // Tervezett

        [ObservableProperty]
        private double _totalReportedHours; // Tény

        [ObservableProperty]
        private double _differenceHours; // Különbség

        [ObservableProperty]
        private Brush _differenceColor = Brushes.Black; // Színkód

        // --- LISTA ---
        [ObservableProperty]
        private ObservableCollection<Employee> _employees = new();

        [ObservableProperty]
        private bool _isLoading;

        // Dátum választó a Dashboardra is jól jön
        [ObservableProperty]
        private int _selectedYear = DateTime.Now.Year;

        [ObservableProperty]
        private int _selectedMonth = DateTime.Now.Month;

        public DashboardViewModel(
            IEmployeeRepository employeeRepository,
            IWorkLogRepository workLogRepository,
            IWeekAllocationRepository weekAllocationRepository,
            WorkTimeCalculatorService calculatorService)
        {
            _employeeRepository = employeeRepository;
            _workLogRepository = workLogRepository;
            _weekAllocationRepository = weekAllocationRepository;
            _calculatorService = calculatorService;

            // Azonnali betöltés
            _ = LoadDashboardData();
        }

        // Ha évet/hónapot vált a user, frissítünk
        async partial void OnSelectedYearChanged(int value) => await LoadDashboardData();
        async partial void OnSelectedMonthChanged(int value) => await LoadDashboardData();

        [RelayCommand]
        private async Task LoadDashboardData()
        {
            if (IsLoading) return;
            IsLoading = true;

            try
            {
                // 1. Dolgozók betöltése
                var employeesList = await _employeeRepository.GetAllActiveAsync();
                Employees.Clear();
                foreach (var emp in employeesList) Employees.Add(emp);
                TotalActiveEmployees = Employees.Count;

                // 2. Heti Osztások (Súlyok) betöltése az adott hónapra
                var allocations = await _weekAllocationRepository.GetByYearAndMonthAsync(SelectedYear, SelectedMonth);

                // Ha nincs allokáció (pl. még nem generáltuk le az évet), akkor nem tudunk számolni
                if (!allocations.Any())
                {
                    TotalExpectedHours = 0;
                    TotalReportedHours = 0;
                    DifferenceHours = 0;
                    return;
                }

                // --- A: TERVEZETT ÓRÁK SZÁMÍTÁSA ---
                double expectedSum = 0;
                foreach (var emp in employeesList)
                {
                    // A Service kiszámolja az emberre eső kötelező órát (figyelembe véve a 6 órásokat, stb.)
                    expectedSum += _calculatorService.CalculateExpectedMonthlyHours(emp, SelectedYear, SelectedMonth, allocations);
                }
                TotalExpectedHours = Math.Round(expectedSum, 1);

                // --- B: JELENTETT (TÉNY) ÓRÁK SZÁMÍTÁSA ---
                double reportedSum = 0;
                foreach (var alloc in allocations)
                {
                    // Lekérjük a heti jelentéseket
                    var logs = await _workLogRepository.GetByYearAndWeekAsync(alloc.Year, alloc.WeekNumber);

                    // Súlyozva összegezzük
                    reportedSum += logs.Sum(l => l.Hours * alloc.Weight);
                }
                TotalReportedHours = Math.Round(reportedSum, 1);

                // --- C: ELTÉRÉS ---
                DifferenceHours = Math.Round(TotalReportedHours - TotalExpectedHours, 1);

                // Színezés: Ha +/- 5 órán belül vagyunk, az Zöld (OK), ha nagy a hiány, Piros
                if (DifferenceHours < -10) DifferenceColor = Brushes.Red;       // Nagy hiány
                else if (DifferenceHours > 10) DifferenceColor = Brushes.Orange; // Gyanús többlet
                else DifferenceColor = Brushes.Green;                            // Rendben
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}