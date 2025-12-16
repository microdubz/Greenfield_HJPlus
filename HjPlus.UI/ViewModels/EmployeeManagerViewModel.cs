using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities;
using HjPlus.Core.Enums;
using HjPlus.Core.Interfaces;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class EmployeeManagerViewModel : ViewModelBase
    {
        private readonly IEmployeeRepository _employeeRepository;

        [ObservableProperty]
        private ObservableCollection<Employee> _employees = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEmployeeSelected))] // <--- EZT ADJUK HOZZÁ: Ha változik a kiválasztott ember, jelezze a bool változását is
        private Employee? _selectedEmployee;

        // Ez a segédtulajdonság mondja meg a felületnek, hogy van-e kiválasztás
        public bool IsEmployeeSelected => SelectedEmployee != null;

        // Új dolgozó hozzáadásához
        [ObservableProperty]
        private string _newEmployeeName = string.Empty;

        // Új státusz hozzáadásához
        [ObservableProperty]
        private DateTime _newStatusDate = DateTime.Today;

        [ObservableProperty]
        private EmploymentType _newStatusType = EmploymentType.FullTime;

        // Enum értékek a ComboBox-hoz
        public ObservableCollection<EmploymentType> EmploymentTypes { get; }

        public EmployeeManagerViewModel(IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
            EmploymentTypes = new ObservableCollection<EmploymentType>(Enum.GetValues(typeof(EmploymentType)).Cast<EmploymentType>());

            // Adatok betöltése
            _ = LoadEmployees();
        }

        private async Task LoadEmployees()
        {
            // JAVÍTÁS: GetAllActiveAsync -> GetAllAsync
            var list = await _employeeRepository.GetAllAsync();

            Employees.Clear();
            foreach (var emp in list)
            {
                Employees.Add(emp);
            }
        }

        [RelayCommand]
        private async Task AddEmployee()
        {
            if (string.IsNullOrWhiteSpace(NewEmployeeName))
            {
                MessageBox.Show("Add meg a dolgozó nevét!");
                return;
            }

            var newEmp = new Employee { Name = NewEmployeeName };

            // Kezdő státusz (alapértelmezett: ma, TELJES)
            newEmp.StatusHistory.Add(new EmployeeStatusHistory
            {
                StartDate = DateTime.Today,
                Status = EmploymentType.FullTime
            });

            await _employeeRepository.AddAsync(newEmp);
            Employees.Add(newEmp);
            SelectedEmployee = newEmp;
            NewEmployeeName = string.Empty;
        }

        [RelayCommand]
        private async Task SaveChanges()
        {
            if (SelectedEmployee != null)
            {
                await _employeeRepository.UpdateAsync(SelectedEmployee);
                MessageBox.Show("Változások mentve!", "Mentés", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        [RelayCommand]
        private void AddStatus()
        {
            if (SelectedEmployee == null) return;

            // Ellenőrzés: van-e már ilyen dátummal?
            if (SelectedEmployee.StatusHistory.Any(x => x.StartDate.Date == NewStatusDate.Date))
            {
                MessageBox.Show("Ezzel a dátummal már létezik státusz bejegyzés!", "Hiba", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Hozzáadás a kollekcióhoz
            SelectedEmployee.StatusHistory.Add(new EmployeeStatusHistory
            {
                EmployeeId = SelectedEmployee.Id, // Fontos az FK miatt!
                StartDate = NewStatusDate,
                Status = NewStatusType
            });

            // Tipp: A nézet frissítéséhez néha kell egy "Refresh" a SelectedEmployee-ra, 
            // de az ObservableCollection általában megoldja.
        }

        [RelayCommand]
        private void DeleteStatus(EmployeeStatusHistory status)
        {
            if (SelectedEmployee != null && status != null)
            {
                SelectedEmployee.StatusHistory.Remove(status);
            }
        }
    }
}