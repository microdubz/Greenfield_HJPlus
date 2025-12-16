using Microsoft.EntityFrameworkCore;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Data;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HjPlus.Infrastructure.Repositories
{
    public class WeekAllocationRepository : IWeekAllocationRepository
    {
        private readonly AppDbContext _context;

        public WeekAllocationRepository(AppDbContext context)
        {
            _context = context;
        }

        // FÁZIS 4: Riportokhoz
        public async Task<List<WeekAllocation>> GetByYearAndMonthAsync(int year, int month)
        {
            return await _context.WeekAllocations
                .Where(w => w.Year == year && w.Month == month)
                .OrderBy(w => w.WeekNumber)
                .ToListAsync();
        }

        // FÁZIS 6: Naptárhoz
        public async Task<List<WeekAllocation>> GetByYearAsync(int year)
        {
            return await _context.WeekAllocations
                .Where(wa => wa.Year == year)
                .OrderBy(wa => wa.WeekNumber)
                .ThenBy(wa => wa.Month)
                .ToListAsync();
        }

        public async Task SaveAllocationsAsync(IEnumerable<WeekAllocation> allocations)
        {
            foreach (var newAllocation in allocations)
            {
                var existing = await _context.WeekAllocations
                    .FirstOrDefaultAsync(wa => wa.Year == newAllocation.Year
                                            && wa.WeekNumber == newAllocation.WeekNumber
                                            && wa.Month == newAllocation.Month);

                if (existing == null)
                {
                    await _context.WeekAllocations.AddAsync(newAllocation);
                }
                else
                {
                    // JAVÍTVA: Weight frissítése
                    existing.Weight = newAllocation.Weight;
                    existing.WorkDays = newAllocation.WorkDays; // Ha van ilyen mező
                    _context.WeekAllocations.Update(existing);
                }
            }
            await _context.SaveChangesAsync();
        }

        public async Task DeleteByYearAsync(int year)
        {
            var allocationsToDelete = await _context.WeekAllocations
                .Where(wa => wa.Year == year)
                .ToListAsync();

            _context.WeekAllocations.RemoveRange(allocationsToDelete);
            await _context.SaveChangesAsync();
        }

        public async Task AddRangeAsync(IEnumerable<WeekAllocation> allocations)
        {
            await _context.WeekAllocations.AddRangeAsync(allocations);
            await _context.SaveChangesAsync();
        }
    }
}