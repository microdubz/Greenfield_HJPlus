using System;
using HjPlus.Core.Enums;

namespace HjPlus.Core.Entities
{
    public class Invoice
    {
        public int Id { get; set; }

        // --- KAPCSOLATOK ---
        public int? ProjectId { get; set; } // Nullable! Ha üres -> "Általános" beszerzés
        public Project? Project { get; set; }

        public int CostCenterId { get; set; }
        public CostCenter CostCenter { get; set; } = null!;

        public int? SupplierId { get; set; }
        public Supplier? Supplier { get; set; }
        public string SupplierNameTemp { get; set; } = string.Empty; // Ha még nincs ID-ja (új beszállító)

        // --- ADATOK ---
        public string InvoiceNumber { get; set; } = string.Empty; // A számlán lévő sorszám (pl. 2025/001)
        public DateTime InvoiceDate { get; set; }
        public decimal Amount { get; set; }
        public string BankCardNumber { get; set; } = string.Empty;

        // A "Hosszú mondat" (Betétlap szövege)
        public string Description { get; set; } = string.Empty;
        public string PurchaseReason { get; set; } = string.Empty;
        // --- WORKFLOW ---
        public InvoiceStatus Status { get; set; } = InvoiceStatus.DirectorApproval;
        public string? InternalSerialNumber { get; set; } // A "Betétlap sorszáma" (amit az asszisztens ad)

        public string Currency { get; set; } = "HUF";         // Pénznem
        public string AdministratorName { get; set; } = "";   // Ügyintéző
        public DateTime? PostedDate { get; set; }             // Postázás dátuma

        // Segédtulajdonság a formázott megjelenítéshez (pl. "10 000 HUF")
        public string FormattedAmount => $"{Amount:N2} {Currency}";

        // --- FÁJLOK ---
        public string OriginalFileName { get; set; } = string.Empty;
        public string StoredFileName { get; set; } = string.Empty; // Számla_...pdf
        public string? CoverSheetFileName { get; set; } // Betétlap_...pdf (csak a végén töltődik ki)
        public DateTime UploadDate { get; set; } = DateTime.Now;
    }
}