using Microsoft.EntityFrameworkCore;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using HjPlus.Core.Enums; // Kell az EmploymentType miatt
using HjPlus.Infrastructure.Data;
using System.Collections.Generic;
using System.Linq; // Kell a Where-hez
using System.Threading.Tasks;

namespace HjPlus.Infrastructure.Repositories
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly AppDbContext _context;

        public EmployeeRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Employee?> GetByNameAsync(string name)
        {
            return await _context.Employees
                .Include(e => e.StatusHistory)
                .Include(e => e.ContractHistory)
                .Include(e => e.OvertimeRecords)
                .FirstOrDefaultAsync(e => e.Name == name);
        }

        // ÚJ: A teljes lista (Kilépettekkel együtt)
        public async Task<List<Employee>> GetAllAsync()
        {
            return await _context.Employees
                .Include(e => e.StatusHistory)
                //.Include(e => e.ContractHistory) // Opcionális, ha nem kell mindenhol
                .OrderBy(e => e.Name)
                .ToListAsync();
        }

        // MÓDOSÍTOTT: Csak az aktívak (Szűrés)
        public async Task<List<Employee>> GetAllActiveAsync()
        {
            // Először lekérünk mindenkit (memóriában szűrünk a komplexitás miatt)
            var allEmployees = await GetAllAsync();

            return allEmployees.Where(e =>
            {
                // Megkeressük a legutolsó (érvényes) státuszt
                var lastStatus = e.StatusHistory
                    .OrderByDescending(h => h.StartDate)
                    .FirstOrDefault();

                // Ha nincs státusza, vagy a státusz NEM "Terminated", akkor aktív
                return lastStatus == null || lastStatus.Status != EmploymentType.Terminated;
            }).ToList();
        }

        public async Task AddAsync(Employee employee)
        {
            await _context.Employees.AddAsync(employee);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Employee employee)
        {
            _context.Employees.Update(employee);
            await _context.SaveChangesAsync();
        }
    }
}