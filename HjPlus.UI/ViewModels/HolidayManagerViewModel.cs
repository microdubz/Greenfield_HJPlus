using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class HolidayManagerViewModel : ViewModelBase
    {
        private readonly ISpecialDateRepository _repository;

        [ObservableProperty]
        private ObservableCollection<SpecialDate> _specialDates = new();

        [ObservableProperty]
        private DateTime _selectedDate = DateTime.Today;

        [ObservableProperty]
        private bool _isWorkDayType = false; // False = Ünnepnap, True = Munkanap (szombat)

        [ObservableProperty]
        private string _description = string.Empty;

        [ObservableProperty]
        private int _filterYear = DateTime.Now.Year;
        async partial void OnFilterYearChanged(int value)
        {
            await SLoadData();
        }

        public HolidayManagerViewModel(ISpecialDateRepository repository)
        {
            _repository = repository;
            _ = LoadData();
        }

     
        [RelayCommand]
        private async Task LoadData()
        {
            // Opcionális: IsBusy jelző használata, ha van
            var list = await _repository.GetByYearAsync(FilterYear);
            SpecialDates.Clear();
            foreach (var item in list) SpecialDates.Add(item);
        }

        [RelayCommand]
        private async Task SLoadData()
        {
            // Opcionális: IsBusy jelző használata, ha van
            var list = await _repository.GetByYearAsync(FilterYear);
            SpecialDates.Clear();
            foreach (var item in list) SpecialDates.Add(item);
        }

        // JAVÍTÁS A MENTÉSNÉL IS (AddDate):
        // Ha sikeres a mentés, érdemes újratölteni a listát, vagy biztosítani, 
        // hogy a hozzáadott elem dátuma egyezik a szűrt évvel.

        [RelayCommand]
        private async Task AddDate()
        {
            var newDate = new SpecialDate
            {
                Date = SelectedDate,
                IsWorkDay = IsWorkDayType,
                Description = string.IsNullOrWhiteSpace(Description)
                    ? (IsWorkDayType ? "Ledolgozós nap" : "Ünnepnap")
                    : Description
            };

            await _repository.AddAsync(newDate);

            // Ha az éppen nézett évhez adtunk hozzá, akkor adjuk a listához
            if (newDate.Date.Year == FilterYear)
            {
                SpecialDates.Add(newDate);
                // Rendezzük újra, hogy szép legyen (opcionális, de hasznos)
                var sorted = new ObservableCollection<SpecialDate>(SpecialDates.OrderBy(d => d.Date));
                SpecialDates.Clear();
                foreach (var s in sorted) SpecialDates.Add(s);
            }
            // Ha másik évre rögzítettünk (pl. előre dolgozunk), ne zavarjuk össze a jelenlegi nézetet.

            // Mezők resetelése
            Description = "";
        }

        [RelayCommand]
        private async Task DeleteDate(SpecialDate item)
        {
            if (item == null) return;
            await _repository.DeleteAsync(item);
            SpecialDates.Remove(item);
        }
    }
}