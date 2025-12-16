using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using HjPlus.Core.Services; // Az új kalkulátor
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class WeeksInMonthsManagerViewModel : ViewModelBase
    {
        private readonly IWeekAllocationRepository _repository;
        private readonly ISpecialDateRepository _specialDateRepository;

        // --- SZŰRŐK ---
        [ObservableProperty]
        private int _selectedYear = DateTime.Now.Year;

        // --- ADATOK ---
        [ObservableProperty]
        private ObservableCollection<WeekAllocation> _allocations = new();

        public WeeksInMonthsManagerViewModel(IWeekAllocationRepository repository, ISpecialDateRepository specialDateRepository)
        {
            _repository = repository;
            _specialDateRepository = specialDateRepository;
            _ = LoadAllocations();
        }

        // A szűrő (SelectedYear) változásakor hívódik (Kész a Community Toolkit Mvvm-mel)
        partial void OnSelectedYearChanged(int value)
        {
            _ = LoadAllocations();
        }

        private async Task LoadAllocations()
        {
            var list = await _repository.GetByYearAsync(SelectedYear);

            Allocations.Clear();
            foreach (var a in list)
            {
                Allocations.Add(a);
            }

            if (!list.Any())
            {
                // Ha nincs adat, felajánljuk a generálást
                if (MessageBox.Show($"Nincs súlyozási adat a(z) {SelectedYear} évre. Akarod automatikusan generálni?",
                                    "Hiányzó adatok", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    await GenerateAllocations();
                }
            }
        }

        [RelayCommand]
        private async Task GenerateAllocations()
        {
            try
            {
                await _repository.DeleteByYearAsync(SelectedYear);

                // 1. Lekérjük a speciális napokat az adatbázisból
                var specialDates = await _specialDateRepository.GetByYearAsync(SelectedYear);

                // 2. Átadjuk a kalkulátornak (az ÚJ metódust hívjuk)
                var newAllocations = WeekAllocationCalculator.CalculateWithWorkDays(SelectedYear, specialDates);

                await _repository.SaveAllocationsAsync(newAllocations);

                MessageBox.Show("Súlyozások sikeresen generálva és mentve!", "Siker", MessageBoxButton.OK, MessageBoxImage.Information);

                // 4. Frissítjük a nézetet
                await LoadAllocations();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a generáláskor: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private async Task SaveChanges()
        {
            try
            {
                // Mivel a felhasználó a DataGrid-ben szerkeszt, itt csak a SaveAll-t hívjuk meg
                await _repository.SaveAllocationsAsync(Allocations.ToList());
                MessageBox.Show("Változások mentve!", "Siker", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadAllocations(); // Újratöltés, hogy a sorrend is rendben legyen
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a mentéskor: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}