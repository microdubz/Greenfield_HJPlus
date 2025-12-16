using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Repositories;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class ProjectDefinitionsViewModel : ViewModelBase
    {
        private readonly IProjectRepository _projectRepository;
        private readonly KnowledgeBaseRepository _kbRepository;

        [ObservableProperty]
        private ObservableCollection<Project> _projects = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsProjectSelected))]
        private Project? _selectedProject;

        public bool IsProjectSelected => SelectedProject != null;

        // Segédmezők az új kód hozzáadásához
        [ObservableProperty]
        private string _newCodePattern = string.Empty;

        [ObservableProperty]
        private bool _isNewCodeExclusion = false; // False = Hozzá tartozó, True = Nem hozzá tartozó (Kivétel)

        public ObservableCollection<ActivityDefinition> AvailableActivities { get; } = new();

        [ObservableProperty] private ActivityDefinition? _selectedActivityForBudget;
        [ObservableProperty] private double _newPlannedHours;

        public ProjectDefinitionsViewModel(IProjectRepository projectRepository, KnowledgeBaseRepository kbRepository)
        {
            _projectRepository = projectRepository;
            _kbRepository = kbRepository;
            _ = LoadProjects();
            _ = LoadActivities(); 
        }
        private async Task LoadActivities()
        {
            var list = await _kbRepository.GetActivitiesAsync();
            AvailableActivities.Clear();
            foreach (var item in list) AvailableActivities.Add(item);
        }

        private async Task LoadProjects()
        {
            var list = await _projectRepository.GetAllWithCodesAsync();
            Projects.Clear();
            // Rendezve adjuk hozzá
            foreach (var p in list.OrderBy(x => x.VgnNumber))
            {
                Projects.Add(p);
            }
        }

        [RelayCommand]
        private void AddNewProject()
        {
            var newProject = new Project
            {
                Name = "Új Projekt",
                Status = "Folyamatban",
                TopicNumber = "",
                VgnNumber = "",
                Customer = "Saját"
            };

            // Még nem mentjük adatbázisba, csak a listához adjuk.
            // A felhasználónak kell majd mentenie.
            // VAGY: Azonnal menthetjük, hogy legyen ID-ja a kódokhoz. Ez biztonságosabb.
            // Csináljuk az azonnali mentést (üresen).

            _projectRepository.AddAsync(newProject).ContinueWith(t =>
            {
                // UI szálra visszatérés
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    Projects.Add(newProject);
                    SelectedProject = newProject;
                });
            });
        }

        [RelayCommand]
        private async Task SaveChanges()
        {
            if (SelectedProject != null)
            {
                await _projectRepository.UpdateAsync(SelectedProject);
                MessageBox.Show("Változások mentve!", "Siker", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        [RelayCommand]
        private async Task DeleteProject()
        {
            if (SelectedProject == null) return;

            if (MessageBox.Show($"Biztosan törlöd a(z) '{SelectedProject.Name}' projektet?", "Megerősítés", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                await _projectRepository.DeleteAsync(SelectedProject);
                Projects.Remove(SelectedProject);
                SelectedProject = null;
            }
        }

        // --- KÓD MINTÁK KEZELÉSE ---

        [RelayCommand]
        private void AddTopicCode()
        {
            if (SelectedProject == null || string.IsNullOrWhiteSpace(NewCodePattern)) return;

            var newCode = new ProjectTopicCode
            {
                ProjectId = SelectedProject.Id,
                CodePattern = NewCodePattern.Trim(),
                IsExclusion = IsNewCodeExclusion
            };

            SelectedProject.TopicCodes.Add(newCode);
            NewCodePattern = string.Empty; // Mező ürítése
            // Tipp: Itt nem hívunk SaveChanges-t, majd a "Mentés" gomb elmenti egyben.
        }

        [RelayCommand]
        private void RemoveTopicCode(ProjectTopicCode code)
        {
            if (SelectedProject != null && code != null)
            {
                SelectedProject.TopicCodes.Remove(code);
            }
        }

        [RelayCommand]
        private void AddBudget()
        {
            if (SelectedProject == null || SelectedActivityForBudget == null || NewPlannedHours <= 0) return;

            // Ellenőrzés: Van-e már ilyen tevékenység a listában?
            var existing = SelectedProject.HourBudgets.FirstOrDefault(b => b.ActivityCode == SelectedActivityForBudget.Code);

            if (existing != null)
            {
                // Ha van, frissítjük
                existing.PlannedHours = NewPlannedHours;
            }
            else
            {
                // Ha nincs, hozzáadjuk
                var budget = new ProjectHourBudget
                {
                    ProjectId = SelectedProject.Id,
                    ActivityCode = SelectedActivityForBudget.Code,
                    PlannedHours = NewPlannedHours
                };
                SelectedProject.HourBudgets.Add(budget);
            }
            // Mezők törlése
            NewPlannedHours = 0;
            // SelectedActivityForBudget = null; // Ezt hagyhatjuk kiválasztva kényelemből
        }
        [RelayCommand]
        private void RemoveBudget(ProjectHourBudget item)
        {
            if (SelectedProject != null && item != null)
            {
                SelectedProject.HourBudgets.Remove(item);
            }
        }
    }
}