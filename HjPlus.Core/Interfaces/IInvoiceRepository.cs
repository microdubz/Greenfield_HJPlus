using System.Collections.Generic;
using System.Threading.Tasks;
using HjPlus.Core.Entities;

namespace HjPlus.Core.Interfaces
{
    public interface IInvoiceRepository
    {
        Task AddAsync(Invoice invoice);
        Task UpdateAsync(Invoice invoice);
        Task<Invoice?> GetByIdAsync(int id);

        // Listák a legördülőkhöz
        Task<List<Invoice>> GetPendingInvoicesAsync(); // A "Függő" lista
        Task<List<Supplier>> GetSuppliersAsync();
        Task<List<CostCenter>> GetCostCentersAsync();

        // Beszállító kezelés
        Task<Supplier> GetOrCreateSupplierAsync(string name);
        // Keresés több feltétel alapján
        Task<string> GenerateNextSerialNumberAsync();

        Task<List<Invoice>> SearchAsync(int? projectId, int? supplierId, DateTime? fromDate, DateTime? toDate, string? invoiceNumber);
    }
}