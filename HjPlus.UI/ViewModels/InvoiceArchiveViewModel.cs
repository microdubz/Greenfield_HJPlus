using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class InvoiceArchiveViewModel : ViewModelBase
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly FileStorageService _fileStorage;

        // --- SZŰRŐK ---
        public ObservableCollection<Project> Projects { get; } = new();
        public ObservableCollection<Supplier> Suppliers { get; } = new();

        [ObservableProperty] private Project? _filterProject;
        [ObservableProperty] private Supplier? _filterSupplier;
        [ObservableProperty] private DateTime? _filterDateFrom;
        [ObservableProperty] private DateTime? _filterDateTo;

        // --- EREDMÉNYEK ---
        [ObservableProperty] private ObservableCollection<Invoice> _invoices = new();

        [ObservableProperty] private decimal _totalSum; // Szűrt összeg
        [ObservableProperty] private int _resultCount;  // Találatok száma
        [ObservableProperty] private string _filterInvoiceNumber = "";
        public InvoiceArchiveViewModel(
            IInvoiceRepository invoiceRepository,
            IProjectRepository projectRepository,
            FileStorageService fileStorage)
        {
            _invoiceRepository = invoiceRepository;
            _projectRepository = projectRepository;
            _fileStorage = fileStorage;

            // Induláskor betöltjük a szűrőlistákat és az összes adatot
            _ = LoadFiltersAndSearch();
        }

        private async Task LoadFiltersAndSearch()
        {
            // 1. Projektek
            var projs = await _projectRepository.GetAllAsync();
            Projects.Clear();
            Projects.Add(new Project { Id = -1, Name = "--- Minden Projekt ---" }); // Speciális "Minden" opció
            Projects.Add(new Project { Id = 0, Name = "Általános / Üzemeltetés" });
            foreach (var p in projs.OrderBy(x => x.Name)) Projects.Add(p);
            FilterProject = Projects.First(); // Default: Minden

            // 2. Beszállítók
            var supps = await _invoiceRepository.GetSuppliersAsync();
            Suppliers.Clear();
            foreach (var s in supps) Suppliers.Add(s);

            // 3. Keresés indítása
            await Search();
        }

        [RelayCommand]  
        private async Task Search()
        {
            int? projId = null;
            if (FilterProject != null && FilterProject.Id != -1) projId = FilterProject.Id;

            int? suppId = FilterSupplier?.Id;

            // ITT ADJUK ÁT AZ ÚJ PARAMÉTERT (FilterInvoiceNumber):
            var results = await _invoiceRepository.SearchAsync(projId, suppId, FilterDateFrom, FilterDateTo, FilterInvoiceNumber);

            Invoices.Clear();
            foreach (var item in results) Invoices.Add(item);

            ResultCount = Invoices.Count;
            TotalSum = Invoices.Sum(i => i.Amount);
        }

        [RelayCommand]
        private void ClearFilters()
        {
            FilterProject = Projects.FirstOrDefault();
            FilterSupplier = null;
            FilterDateFrom = null;
            FilterDateTo = null;

            // Törléskor ezt is ürítjük
            FilterInvoiceNumber = "";

            _ = Search();
        }

        // --- FÁJL MEGNYITÁS ---
        [RelayCommand]
        private void OpenInvoiceFile(Invoice invoice)
        {
            try
            {
                if (!string.IsNullOrEmpty(invoice.StoredFileName))
                    _fileStorage.OpenFile(invoice.StoredFileName);
                else
                    MessageBox.Show("Ehhez a tételhez nincs csatolt számla fájl.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a megnyitáskor: {ex.Message}");
            }
        }

        [RelayCommand]
        private void OpenCoverSheet(Invoice invoice)
        {
            try
            {
                if (!string.IsNullOrEmpty(invoice.CoverSheetFileName))
                    _fileStorage.OpenFile(invoice.CoverSheetFileName);
                else
                    MessageBox.Show("Ehhez a tételhez még nincs kész betétlap.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a megnyitáskor: {ex.Message}");
            }
        }
    }
}