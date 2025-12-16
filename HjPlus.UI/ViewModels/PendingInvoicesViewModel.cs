using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HjPlus.Core.Entities;
using HjPlus.Core.Enums;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Services;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace HjPlus.UI.ViewModels
{
    public partial class PendingInvoicesViewModel : ViewModelBase
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly FileStorageService _fileStorage;

        // --- ADATOK ---
        [ObservableProperty]
        private ObservableCollection<Invoice> _pendingInvoices = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsInvoiceSelected))]
        [NotifyPropertyChangedFor(nameof(NextStepText))]
        [NotifyPropertyChangedFor(nameof(CanAdvance))]
        private Invoice? _selectedInvoice;

        public bool IsInvoiceSelected => SelectedInvoice != null;

        // --- PDF MEGJELENÍTÉS ---
        [ObservableProperty] private string _pdfSource = "about:blank";
        [ObservableProperty] private bool _isPdfVisible;

        public PendingInvoicesViewModel(
            IInvoiceRepository invoiceRepository,
            FileStorageService fileStorage)
        {
            _invoiceRepository = invoiceRepository;
            _fileStorage = fileStorage;

            _ = LoadPending();
        }

        // --- STÁTUSZ SZÖVEG LOGIKA ---
        public string NextStepText => SelectedInvoice?.Status switch
        {
            InvoiceStatus.DirectorApproval => "Jóváhagyás (-> Titkárság)",
            InvoiceStatus.SecretariatApproval => "Jóváhagyás (-> Postázandó)",
            InvoiceStatus.ReadyForPost => "Kipostázva (-> KÉSZ)",
            _ => "Lezárva"
        };

        public bool CanAdvance => SelectedInvoice != null && SelectedInvoice.Status != InvoiceStatus.Posted;

        // --- ESEMÉNYEK ---

        // Amikor a felhasználó rákattint egy sorra a listában
        // Amikor a felhasználó rákattint egy sorra a listában
        partial void OnSelectedInvoiceChanged(Invoice? value)
        {
            // UI Frissítés
            OnPropertyChanged(nameof(IsInvoiceSelected));
            OnPropertyChanged(nameof(NextStepText));
            OnPropertyChanged(nameof(CanAdvance));

            if (value != null && !string.IsNullOrEmpty(value.StoredFileName))
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string fullPath = "";

                // 1. STRATÉGIA: Megnézzük, hátha teljes útvonal van mentve, vagy relatív a gyökértől
                string pathStrategy1 = Path.IsPathRooted(value.StoredFileName)
                    ? value.StoredFileName
                    : Path.Combine(baseDir, value.StoredFileName);

                if (File.Exists(pathStrategy1))
                {
                    fullPath = pathStrategy1;
                }
                else
                {
                    // 2. STRATÉGIA: Ha az 1. nem jött be, megpróbáljuk a Projekt Mappájában keresni
                    // Feltételezzük a struktúrát: ProjectData / {ProjectID} / Számlák / {Fájlnév}

                    int projId = value.ProjectId ?? 0;
                    // Ha a StoredFileName már tartalmazza az útvonalat, akkor csak a fájlnevet vesszük ki
                    string justFileName = Path.GetFileName(value.StoredFileName);

                    string pathStrategy2 = Path.Combine(baseDir, "ProjectData", projId.ToString(), "Számlák", justFileName);

                    if (File.Exists(pathStrategy2))
                    {
                        fullPath = pathStrategy2;
                    }
                }

                // EREDMÉNY VIZSGÁLATA
                if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
                {
                    // SIKER!
                    PdfSource = new Uri(fullPath).AbsoluteUri;
                    IsPdfVisible = true;
                }
                else
                {
                    // HIBA! Nem találtuk meg semelyik módszerrel.
                    // Kiírjuk a Debug infót, hogy lásd, mit keresett a gép.

                    MessageBox.Show(
                        $"A rendszer nem találja a PDF fájlt!\n\n" +
                        $"1. Keresett hely (Direkt): {pathStrategy1}\n" +
                        $"2. Keresett hely (Projekt mappában): {Path.Combine(baseDir, "ProjectData", (value.ProjectId ?? 0).ToString(), "Számlák", Path.GetFileName(value.StoredFileName))}\n\n" +
                        $"Adatbázisban lévő érték: {value.StoredFileName}",
                        "Fájl Hiba", MessageBoxButton.OK, MessageBoxImage.Warning);

                    PdfSource = "about:blank";
                    IsPdfVisible = false; // Ezért látod a "PDF Betöltése..." szöveget
                }
            }
            else
            {
                PdfSource = "about:blank";
                IsPdfVisible = false;
            }
        }

        // --- PARANCSOK ---

        [RelayCommand]
        private async Task LoadPending()
        {
            // Betöltjük azokat, amik még nincsenek "Kipostázva" (Posted)
            var list = await _invoiceRepository.GetPendingInvoicesAsync();
            PendingInvoices.Clear();
            foreach (var item in list) PendingInvoices.Add(item);
        }

        [RelayCommand]
        private async Task AdvanceWorkflow()
        {
            if (SelectedInvoice == null) return;

            var current = SelectedInvoice.Status;

            // Státusz léptetése a következő fázisba
            switch (current)
            {
                case InvoiceStatus.DirectorApproval:
                    SelectedInvoice.Status = InvoiceStatus.SecretariatApproval;
                    break;
                case InvoiceStatus.SecretariatApproval:
                    SelectedInvoice.Status = InvoiceStatus.ReadyForPost;
                    break;
                case InvoiceStatus.ReadyForPost:
                    SelectedInvoice.Status = InvoiceStatus.Posted; // KÉSZ
                    SelectedInvoice.PostedDate = DateTime.Now;
                    break;
                default:
                    return; // Ha már kész, nem csinálunk semmit
            }

            // Mentés az adatbázisba
            await _invoiceRepository.UpdateAsync(SelectedInvoice);

            // Frissítjük a nézetet (Gombok felirata, állapota)
            OnPropertyChanged(nameof(NextStepText));
            OnPropertyChanged(nameof(CanAdvance));
            OnPropertyChanged(nameof(SelectedInvoice)); // Grid frissítése

            // Ha elérte a végét (Posted), kivesszük a listából
            if (SelectedInvoice.Status == InvoiceStatus.Posted)
            {
                PendingInvoices.Remove(SelectedInvoice);
                SelectedInvoice = null;

                MessageBox.Show("A számla folyamata lezárult, átkerült az Archívumba.", "Kész", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Gomb a Betétlap megnyitásához (Word)
        [RelayCommand]
        private void OpenCoverSheet()
        {
            if (SelectedInvoice != null && !string.IsNullOrEmpty(SelectedInvoice.CoverSheetFileName))
            {
                try
                {
                    _fileStorage.OpenFile(SelectedInvoice.CoverSheetFileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Nem sikerült megnyitni a fájlt: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Ehhez a számlához nincs csatolva betétlap.");
            }
        }
    }
}