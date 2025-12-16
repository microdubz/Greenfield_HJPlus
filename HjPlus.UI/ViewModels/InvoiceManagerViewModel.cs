using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities;
using HjPlus.Core.Enums;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Services;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class InvoiceManagerViewModel : ViewModelBase
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly FileStorageService _fileStorage;
        private readonly DocumentGeneratorService _docGenerator;
        // --- LISTÁK (Legördülőkhöz) ---
        public ObservableCollection<Project> Projects { get; } = new();
        public ObservableCollection<CostCenter> CostCenters { get; } = new();
        public ObservableCollection<Supplier> Suppliers { get; } = new();

        public ObservableCollection<string> Currencies { get; } = new() { "CHF", "EUR", "GBP", "HUF","USD"};

        [ObservableProperty] private string _selectedCurrency = "HUF";
        [ObservableProperty] private string _administratorName = "Lajtos Orsolya";
        // --- ŰRLAP MEZŐK ---
        [ObservableProperty] private Project? _selectedProject;
        [ObservableProperty] private CostCenter? _selectedCostCenter;
        [ObservableProperty] private Supplier? _selectedSupplier;

        [ObservableProperty] private string _supplierNameText = ""; // Ha új beszállító
        [ObservableProperty] private string _invoiceNumber = "";
        [ObservableProperty] private DateTime _invoiceDate = DateTime.Today;
        [ObservableProperty] private double _amount;
        [ObservableProperty] private string _bankCardNumber = "1234 5678 9876 5432"; // Ezt majd konfigurálhatóvá tesszük
        [ObservableProperty] private string _description = "";    // Sablon szöveg (Auto)
        [ObservableProperty] private string _purchaseReason = ""; // Konkrét ok (Kézi)
        //AdministratorName = "Alapértelmezett Ügyintéző"; // Vagy üres


        // --- FÁJL KEZELÉS ---
        [ObservableProperty] private string _pdfSource = "about:blank"; // A megjelenítendő fájl útvonala
        [ObservableProperty] private bool _isFileLoaded;
        private string _tempFilePath = ""; // Az eredeti fájl helye

        public InvoiceManagerViewModel(
            IInvoiceRepository invoiceRepository,
            IProjectRepository projectRepository,
            FileStorageService fileStorage,
            DocumentGeneratorService docGenerator)
        {
            _invoiceRepository = invoiceRepository;
            _projectRepository = projectRepository;
            _fileStorage = fileStorage;
            _docGenerator = docGenerator;

            _ = LoadData();
            
        }

        private async Task LoadData()
        {
            // Projektek betöltése
            var projs = await _projectRepository.GetAllWithCodesAsync();
            Projects.Clear();
            // Hozzáadunk egy "Általános / Üzemeltetés" opciót (NULL Project)
            // Ezt a UI-n trükkösen jelenítjük meg, vagy a lista első eleme egy "Dummy" projekt lesz
            Projects.Add(new Project { Id = 0, Name = "--- Általános / Üzemeltetés ---" });
            foreach (var p in projs.OrderBy(x => x.Name)) Projects.Add(p);

            // Költséghelyek
            var ccs = await _invoiceRepository.GetCostCentersAsync();
            CostCenters.Clear();
            foreach (var c in ccs) CostCenters.Add(c);

            // Beszállítók
            var supps = await _invoiceRepository.GetSuppliersAsync();
            Suppliers.Clear();
            foreach (var s in supps) Suppliers.Add(s);
        }

        // --- INTELLIGENS KITÖLTÉS ---
        async partial void OnSelectedProjectChanged(Project? value)
        {
            if (value == null) return;

            if (value.Id == 0) // Általános kiválasztása
            {
                // Resetelünk, engedélyezzük a kézi választást
                
                Description = "Általános beszerzés: ";
                SelectedCostCenter = null;
            }
            else
            {
                // PROJEKT KIVÁLASZTÁSA -> AUTO KITÖLTÉS

                // 1. Költséghely (ha van default)
                if (value.DefaultCostCenterId.HasValue)
                {
                    SelectedCostCenter = CostCenters.FirstOrDefault(c => c.Id == value.DefaultCostCenterId);
                }

                // 2. Betétlap szöveg (Memória)
                if (!string.IsNullOrEmpty(value.DefaultInvoiceDescription))
                {
                    Description = value.DefaultInvoiceDescription;
                }
                else
                {
                    Description = $"amely a {value.Name} projekthez szükséges anyagokat/szolgáltatást tartalmazza.";
                }
                PurchaseReason = "";
                /*
                if (!string.IsNullOrEmpty(value.DefaultAdministrator))
                {
                    AdministratorName = value.DefaultAdministrator;
                }
                else
                {
                    // Ha még nincs, hagyjuk üresen vagy egy globális defaultot adunk
                    AdministratorName = "";
                }
                */
            }
        }

        // --- FÁJL BEHÚZÁS ---
        [RelayCommand]
        private void FileDropped(string[] files)
        {
            if (files.Length > 0)
            {
                var file = files[0];
                if (Path.GetExtension(file).ToLower() == ".pdf")
                {
                    _tempFilePath = file;
                    PdfSource = file; // Megjelenítés a WebView2-ben
                    IsFileLoaded = true;
                }
                else
                {
                    MessageBox.Show("Csak PDF fájlokat fogadunk el!");
                }
            }
        }

        [RelayCommand]
        private void BrowseFile()
        {
            var dialog = new OpenFileDialog { Filter = "PDF fájlok (*.pdf)|*.pdf" };
            if (dialog.ShowDialog() == true)
            {
                FileDropped(new[] { dialog.FileName });
            }
        }

        // --- MENTÉS ---
        [RelayCommand]
        private async Task SaveInvoice()
        {
            if (!IsFileLoaded) { MessageBox.Show("Nincs feltöltve számla!"); return; }
            if (SelectedProject == null) { MessageBox.Show("Válassz projektet (vagy Általánost)!"); return; }
            if (SelectedCostCenter == null) { MessageBox.Show("A Költséghely kötelező!"); return; }
            if (string.IsNullOrWhiteSpace(InvoiceNumber) || Amount <= 0) { MessageBox.Show("Számlaszám és Összeg kötelező!"); return; }

            try
            {
                // 1. Beszállító (GetOrCreate) ... (marad)
                string supName = SelectedSupplier != null ? SelectedSupplier.Name : SupplierNameText;
                var supplier = await _invoiceRepository.GetOrCreateSupplierAsync(supName);

                // 2. Sorszám Generálás (ÚJ!)
                string serialNum = await _invoiceRepository.GenerateNextSerialNumberAsync();

                // 3. Betétlap Generálás (AZONNAL!)
                string projectCode = SelectedProject.Id == 0 ? "Általános" : SelectedProject.VgnNumber; // Vagy Name

                // A PDF generátor hívása
                string docPath = await _docGenerator.GenerateCoverSheetAsync(
                    serialNum,           // Most már van sorszámunk!
                    projectCode,
                    Description,         // Sablon
                    PurchaseReason,      // Konkrét ok
                    SelectedCostCenter.Name,
                    supplier.Name,
                    (decimal)Amount,
                    DateTime.Now,
                    InvoiceDate,
                    InvoiceNumber,
                    BankCardNumber
                );

                // 4. Fájlok Mozgatása
                int projId = SelectedProject.Id == 0 ? 0 : SelectedProject.Id;

                // Számla mentése
                string storedInvoicePath = await _fileStorage.SaveFileAsync(_tempFilePath, projId, "Számlák");
                // Betétlap mentése
                string storedDocPath = await _fileStorage.SaveFileAsync(docPath, projId, "Betétlapok");

                // 5. DB Mentés
                var invoice = new Invoice
                {
                    ProjectId = SelectedProject.Id == 0 ? null : SelectedProject.Id,
                    CostCenterId = SelectedCostCenter.Id,
                    SupplierId = supplier.Id,
                    InvoiceNumber = InvoiceNumber,
                    InvoiceDate = InvoiceDate,
                    Amount = (decimal)Amount,
                    BankCardNumber = BankCardNumber,
                    Description = Description,
                    PurchaseReason = PurchaseReason,
                    Currency = SelectedCurrency,       // <--- ÚJ
                    AdministratorName = AdministratorName, // <--- ÚJ

                    // FONTOS VÁLTOZÁSOK:
                    Status = InvoiceStatus.DirectorApproval, // Azonnal az első státuszba lép
                    InternalSerialNumber = serialNum,        // Van sorszám

                    OriginalFileName = Path.GetFileName(_tempFilePath),
                    StoredFileName = storedInvoicePath,
                    CoverSheetFileName = storedDocPath,      // Van betétlap
                    UploadDate = DateTime.Now
                };

                // Memória frissítése (Learning)
                if (invoice.ProjectId.HasValue && !string.IsNullOrWhiteSpace(Description))
                {
                    var proj = await _projectRepository.GetByIdAsync(invoice.ProjectId.Value);
                    if (proj != null)
                    {
                        proj.DefaultInvoiceDescription = Description;
                        proj.DefaultAdministrator = AdministratorName;
                        await _projectRepository.UpdateAsync(proj);
                    }
                }

                await _invoiceRepository.AddAsync(invoice);

                MessageBox.Show($"Számla rögzítve!\nSorszám: {serialNum}\nStátusz: Igazgatói jóváhagyáson.", "Siker", MessageBoxButton.OK, MessageBoxImage.Information);

                // Reset...
                PdfSource = "about:blank";
                IsFileLoaded = false;
                // ...
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba: {ex.Message}");
            }
        }
    }
}