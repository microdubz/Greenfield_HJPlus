using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection; // A Scope létrehozáshoz
using System;
using System.Windows.Input;

namespace HjPlus.UI.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly IServiceProvider _serviceProvider;

        // Ez tárolja, hogy épp melyik "aloldal" látszik (Dashboard, Dolgozók, stb.)
        private ViewModelBase _currentView;
        public ViewModelBase CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView, value);
        }

        // Parancsok a menügombokhoz
        public ICommand NavigateToDashboardCommand { get; }
        public ICommand NavigateToEmployeesCommand { get; }
        public ICommand NavigateToSettingsCommand { get; }
        public ICommand NavigateToJelentesekCommand { get; }
        public ICommand NavigateToReportsCommand { get; }
        public ICommand NavigateToProjectsCommand { get; }
        public ICommand NavigateToWorkLogEditorCommand { get; }
        public ICommand NavigateToWeeksInMonthsManagerCommand { get; }
        public ICommand NavigateToHolidayManagerCommand { get; }
        public ICommand NavigateToComplianceCommand { get; }
        public ICommand NavigateToKnowledgeBaseCommand { get; }
        public ICommand NavigateToInvoiceManagerCommand { get; }
        public ICommand NavigateToPendingInvoicesCommand { get; }
        public ICommand NavigateToInvoiceArchiveCommand { get; }
        public MainViewModel(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;

            // Navigációs parancsok definiálása
            NavigateToDashboardCommand = new RelayCommand(NavigateToDashboard);
            NavigateToEmployeesCommand = new RelayCommand(NavigateToEmployees);
            NavigateToSettingsCommand = new RelayCommand(NavigateToSettings);
            NavigateToJelentesekCommand = new RelayCommand(NavigateToJelentesek);
            NavigateToReportsCommand = new RelayCommand(NavigateToReports);
            NavigateToProjectsCommand = new RelayCommand(NavigateToProjects);
            NavigateToWorkLogEditorCommand = new RelayCommand(NavigateToWorkLogEditor);
            NavigateToWeeksInMonthsManagerCommand = new RelayCommand(NavigateToWeeksInMonthsManager);
            NavigateToHolidayManagerCommand = new RelayCommand(NavigateToHolidayManager);
            NavigateToComplianceCommand = new RelayCommand(NavigateToCompliance);
            NavigateToKnowledgeBaseCommand = new RelayCommand(NavigateToKnowledgeBase);
            NavigateToInvoiceManagerCommand = new RelayCommand(NavigateToInvoiceManager);
            NavigateToPendingInvoicesCommand = new RelayCommand(NavigateToPendingInvoices);
            NavigateToInvoiceArchiveCommand = new RelayCommand(NavigateToInvoiceArchive);

            // Induláskor a Dashboardot töltjük be alapból
            NavigateToDashboard();
        }

        private void NavigateToDashboard()
        {
            // A DI konténerből kérjük el az új ViewModelt
            // CurrentView = _serviceProvider.GetRequiredService<DashboardViewModel>();
            // MEGJEGYZÉS: Ezt akkor írd vissza, ha már létrehoztuk a DashboardViewModel-t!
            // Addig egy ideiglenes megoldás:
            CurrentView = _serviceProvider.GetRequiredService<DashboardViewModel>();
        }

        private void NavigateToEmployees()
        {
             CurrentView = _serviceProvider.GetRequiredService<EmployeeManagerViewModel>();
        }
        private void NavigateToSettings()
        {
            CurrentView = _serviceProvider.GetRequiredService<BeallitasokViewModel>();
        }
        private void NavigateToJelentesek()
        {
            CurrentView = _serviceProvider.GetRequiredService<JelentesekViewModel>();
        }
        private void NavigateToReports()
        {
            CurrentView = _serviceProvider.GetRequiredService<ReportViewModel>();
        }
        private void NavigateToProjects()
        {
            CurrentView = _serviceProvider.GetRequiredService<ProjectDefinitionsViewModel>();
        }
        private void NavigateToWorkLogEditor()
        {
            CurrentView = _serviceProvider.GetRequiredService<WorkLogEditorViewModel>();
        }
        private void NavigateToWeeksInMonthsManager()
        {
            CurrentView = _serviceProvider.GetRequiredService<WeeksInMonthsManagerViewModel>();
        }
        private void NavigateToHolidayManager()
        {
            CurrentView = _serviceProvider.GetRequiredService<HolidayManagerViewModel>();
        }
        private void NavigateToCompliance()
        {
            CurrentView = _serviceProvider.GetRequiredService<ComplianceViewModel>();
        }
        private void NavigateToKnowledgeBase()
        {
            CurrentView = _serviceProvider.GetRequiredService<KnowledgeBaseManagerViewModel>();
        }
        private void NavigateToInvoiceManager()
        {
            CurrentView = _serviceProvider.GetRequiredService<InvoiceManagerViewModel>();
        }
        private void NavigateToPendingInvoices()
        {
            CurrentView = _serviceProvider.GetRequiredService<PendingInvoicesViewModel>();
        }
        private void NavigateToInvoiceArchive()
        {
            CurrentView = _serviceProvider.GetRequiredService<InvoiceArchiveViewModel>();
        }
    }
}