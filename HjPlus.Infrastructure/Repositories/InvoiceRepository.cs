using Microsoft.EntityFrameworkCore;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using HjPlus.Core.Enums;
using HjPlus.Infrastructure.Data;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace HjPlus.Infrastructure.Repositories
{
    public class InvoiceRepository : IInvoiceRepository
    {
        private readonly AppDbContext _context;

        public InvoiceRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Invoice invoice)
        {
            await _context.Invoices.AddAsync(invoice);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Invoice invoice)
        {
            _context.Invoices.Update(invoice);
            await _context.SaveChangesAsync();
        }

        public async Task<Invoice?> GetByIdAsync(int id)
        {
            return await _context.Invoices
                .Include(i => i.Project)
                .Include(i => i.Supplier)
                .Include(i => i.CostCenter)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task<List<Invoice>> GetPendingInvoicesAsync()
        {
            // MÓDOSÍTÁS: Nem "Pending"-et keresünk, hanem mindent, ami NEM "Posted" (Kész)
            return await _context.Invoices
                .Where(i => i.Status != InvoiceStatus.Posted) // <--- ITT A VÁLTOZÁS
                .Include(i => i.Project)
                .Include(i => i.Supplier)
                .Include(i => i.CostCenter)
                .OrderBy(i => i.UploadDate)
                .ToListAsync();
        }

        public async Task<List<Supplier>> GetSuppliersAsync()
        {
            return await _context.Suppliers.OrderBy(s => s.Name).ToListAsync();
        }

        public async Task<List<CostCenter>> GetCostCentersAsync()
        {
            return await _context.CostCenters.OrderBy(c => c.Code).ToListAsync();
        }

        public async Task<Supplier> GetOrCreateSupplierAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A beszállító neve nem lehet üres.");

            var cleanName = name.Trim();

            // Megnézzük, létezik-e már (kis/nagybetű függetlenül)
            var existing = await _context.Suppliers
                .FirstOrDefaultAsync(s => s.Name.ToLower() == cleanName.ToLower());

            if (existing != null)
            {
                return existing;
            }

            // Ha nincs, létrehozzuk
            var newSupplier = new Supplier { Name = cleanName };
            _context.Suppliers.Add(newSupplier);
            await _context.SaveChangesAsync(); // Azonnal mentjük, hogy legyen ID-ja

            return newSupplier;
        }

        public async Task<List<Invoice>> SearchAsync(int? projectId, int? supplierId, DateTime? fromDate, DateTime? toDate, string? invoiceNumber)
        {
            var query = _context.Invoices
                .Include(i => i.Project)
                .Include(i => i.Supplier)
                .Include(i => i.CostCenter)
                .AsQueryable();

            // Csak a véglegesített (Approved) számlákat mutassuk, vagy mindet?
            // Egyelőre mutassuk mindet, vagy csak a Várakozó/Kész státuszúakat.
            // query = query.Where(i => i.Status == InvoiceStatus.Approved); // Ha csak a kész kell

            if (projectId.HasValue)
            {
                // Ha 0-t kapunk, az az Általános (ProjectId == null)
                if (projectId == 0) query = query.Where(i => i.ProjectId == null);
                else query = query.Where(i => i.ProjectId == projectId);
            }

            if (supplierId.HasValue)
            {
                query = query.Where(i => i.SupplierId == supplierId);
            }

            if (fromDate.HasValue)
            {
                query = query.Where(i => i.InvoiceDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(i => i.InvoiceDate <= toDate.Value);
            }
            if (!string.IsNullOrWhiteSpace(invoiceNumber))
            {
                // Tartalmazás vizsgálat (Contains), így elég csak a szám egy részét beírni
                query = query.Where(i => i.InvoiceNumber.Contains(invoiceNumber));
            }

            return await query.OrderByDescending(i => i.InvoiceDate).ToListAsync();
        }
        public async Task<string> GenerateNextSerialNumberAsync()
        {
            int currentYear = DateTime.Now.Year;
            string prefix = $"{currentYear}/"; // Pl. "2025/"

            // Megkeressük az idei év utolsó sorszámát
            // Ehhez feltételezzük, hogy az InternalSerialNumber "YYYY/NNN" formátumú
            var lastInvoice = await _context.Invoices
                .Where(i => i.InternalSerialNumber != null && i.InternalSerialNumber.StartsWith(prefix))
                .OrderByDescending(i => i.InternalSerialNumber) // Szöveges rendezés, de ha fix a hossz, működik
                .FirstOrDefaultAsync();

            int nextNum = 1;
            if (lastInvoice != null && !string.IsNullOrEmpty(lastInvoice.InternalSerialNumber))
            {
                // Levágjuk az évet (5 karakter: "2025/") és parszoljuk a végét
                string numPart = lastInvoice.InternalSerialNumber.Substring(5);
                if (int.TryParse(numPart, out int lastNum))
                {
                    nextNum = lastNum + 1;
                }
            }

            // Formátum: 2025/001 (3 számjegyre paddingolva)
            return $"MVV/64-{nextNum:D3}/{currentYear}";
        }
    }
}