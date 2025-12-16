using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.DomainServices;
using HjPlus.Core.Entities;
using HjPlus.Infrastructure.Repositories;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class KnowledgeBaseManagerViewModel : ViewModelBase
    {
        private readonly KnowledgeBaseRepository _repository;
        private readonly CodeDecoderService _decoderService;

        // --- TAB 1: Tevékenységek (Activities) ---
        [ObservableProperty]
        private ObservableCollection<ActivityDefinition> _activities = new();

        [ObservableProperty] private string _newActCode = "";
        [ObservableProperty] private string _newActName = "";

        // --- TAB 2: Részegységek (Components) ---
        [ObservableProperty]
        private ObservableCollection<ProjectComponent> _components = new();

        [ObservableProperty] private string _newCompPrefix = ""; // XXX
        [ObservableProperty] private string _newCompSuffix = ""; // ZZ
        [ObservableProperty] private string _newCompName = "";

        public KnowledgeBaseManagerViewModel(
            KnowledgeBaseRepository repository,
            CodeDecoderService decoderService)
        {
            _repository = repository;
            _decoderService = decoderService;
            _ = LoadData();
        }

        [RelayCommand]
        private async Task LoadData()
        {
            var acts = await _repository.GetActivitiesAsync();
            Activities.Clear();
            foreach (var a in acts) Activities.Add(a);

            var comps = await _repository.GetComponentsAsync();
            Components.Clear();
            foreach (var c in comps) Components.Add(c);
        }

        // --- CACHE FRISSÍTÉS ---
        private async Task RefreshDecoderCache()
        {
            // Újratöltjük a DecoderService-t, hogy mindenhol frissüljenek a nevek
            var acts = await _repository.GetActivitiesAsync();
            var comps = await _repository.GetComponentsAsync();
            _decoderService.Initialize(acts, comps);
        }

        // ==========================
        // TEVÉKENYSÉG MŰVELETEK
        // ==========================

        [RelayCommand]
        private async Task AddActivity()
        {
            if (string.IsNullOrWhiteSpace(NewActCode) || string.IsNullOrWhiteSpace(NewActName)) return;

            var newEntity = new ActivityDefinition { Code = NewActCode, Name = NewActName, Group = "Villamos" };
            await _repository.AddActivityAsync(newEntity);
            Activities.Add(newEntity);

            NewActCode = ""; NewActName = ""; // Reset
            await RefreshDecoderCache();
        }

        [RelayCommand]
        private async Task SaveActivity(ActivityDefinition item)
        {
            if (item == null) return;
            await _repository.UpdateActivityAsync(item);
            await RefreshDecoderCache();
        }

        [RelayCommand]
        private async Task DeleteActivity(ActivityDefinition item)
        {
            if (item == null) return;
            if (MessageBox.Show("Biztosan törlöd?", "Törlés", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _repository.DeleteActivityAsync(item);
                Activities.Remove(item);
                await RefreshDecoderCache();
            }
        }

        // ==========================
        // RÉSZEGYSÉG MŰVELETEK
        // ==========================

        [RelayCommand]
        private async Task AddComponent()
        {
            if (string.IsNullOrWhiteSpace(NewCompPrefix) || string.IsNullOrWhiteSpace(NewCompSuffix) || string.IsNullOrWhiteSpace(NewCompName)) return;

            var newEntity = new ProjectComponent { Prefix = NewCompPrefix, Suffix = NewCompSuffix, Name = NewCompName };
            await _repository.AddComponentAsync(newEntity);
            Components.Add(newEntity);

            NewCompPrefix = ""; NewCompSuffix = ""; NewCompName = ""; // Reset
            await RefreshDecoderCache();
        }

        [RelayCommand]
        private async Task SaveComponent(ProjectComponent item)
        {
            if (item == null) return;
            await _repository.UpdateComponentAsync(item);
            await RefreshDecoderCache();
        }

        [RelayCommand]
        private async Task DeleteComponent(ProjectComponent item)
        {
            if (item == null) return;
            if (MessageBox.Show("Biztosan törlöd?", "Törlés", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _repository.DeleteComponentAsync(item);
                Components.Remove(item);
                await RefreshDecoderCache();
            }
        }
    }
}