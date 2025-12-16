using System;
using System.IO;
using System.Threading.Tasks;
using Xceed.Words.NET; // A DocX névtér

namespace HjPlus.Infrastructure.Services
{
    public class DocumentGeneratorService
    {
        private readonly string _templatePath;
        private readonly string _tempOutputFolder;

        public DocumentGeneratorService()
        {
            // A sablon helye: Az alkalmazás mappája / Templates / Betetlap_Template.docx
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _templatePath = Path.Combine(baseDir, "Templates", "Betetlap_Template.docx");

            // Ideiglenes mappa a generáláshoz
            _tempOutputFolder = Path.Combine(baseDir, "TempGenerated");
            if (!Directory.Exists(_tempOutputFolder)) Directory.CreateDirectory(_tempOutputFolder);
        }

        public async Task<string> GenerateCoverSheetAsync(
            string serialNumber,
            string projectCode, // Projekt ID vagy VGN
            string description, // A hosszú mondat
            string purchaseReason,
            string costCenter,
            string supplier,
            decimal amount,
            DateTime date,
            DateTime invoiceDate,
            string invoiceNumber,
            string cardNum)
        {
            // Ellenőrizzük, megvan-e a sablon
            if (!File.Exists(_templatePath))
            {
                throw new FileNotFoundException($"Nem találom a Word sablont itt: {_templatePath}\nKérlek hozz létre egy 'Templates' mappát és tedd bele a fájlt!");
            }

            // Fájlnév generálás: Betétlap_{Sorszám}_{Beszállító}.docx
            // Tisztítjuk a fájlnevet
            string safeSupplier = string.Join("", supplier.Split(Path.GetInvalidFileNameChars()));
            string fileName = $"Betétlap_{safeSupplier}_{date.ToString("yyyy.MM.dd.")}_{amount}.docx";
            string outputPath = Path.Combine(_tempOutputFolder, fileName);

            // A DocX művelet nem async, ezért Task.Run-ba csomagoljuk a UI blokkolás elkerülésére
            await Task.Run(() =>
            {
                // 1. Sablon betöltése
                using (var doc = DocX.Load(_templatePath))
                {
                    // 2. Keres és Cserél (Search & Replace)
                    // A sablonban {kulcs} formában kell lenniük a mezőknek

                    doc.ReplaceText("{betétlap sorszáma}", serialNumber);
                    doc.ReplaceText("{kártyaszám}", cardNum);
                    doc.ReplaceText("{betétlap leírása}", description ?? ""); // Hosszú szöveg
                    doc.ReplaceText("{vásárlás oka}", purchaseReason ?? "");
                    doc.ReplaceText("{projekt száma}", projectCode);
                    doc.ReplaceText("{költséghely}", costCenter);

                    doc.ReplaceText("{számla sz.}", invoiceNumber);
                    doc.ReplaceText("{beszállító}", supplier);

                    // Dátum és Összeg formázás
                    doc.ReplaceText("{számla kelte}", invoiceDate.ToString("yyyy.MM.dd."));
                    doc.ReplaceText("{számla összege}", amount.ToString("N0") + " Ft"); // Pl. 12 500 Ft
                    doc.ReplaceText("{dátum}", date.ToString("yyyy.MM.dd."));

                    // 3. Mentés
                    doc.SaveAs(outputPath);
                }
            });

            return outputPath; // Visszaadjuk az elkészült fájl útvonalát
        }
    }
}