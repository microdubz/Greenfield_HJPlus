using System.Collections.Generic;
using System.Threading.Tasks;
using HjPlus.Core.Entities;

namespace HjPlus.Core.Interfaces
{
    public interface IWeekAllocationRepository
    {
        // FÁZIS 4-ből (Riportnak kell):
        Task<List<WeekAllocation>> GetByYearAndMonthAsync(int year, int month);

        // FÁZIS 6-ból (Naptárnak kell):
        Task<List<WeekAllocation>> GetByYearAsync(int year);
        Task SaveAllocationsAsync(IEnumerable<WeekAllocation> allocations);
        Task DeleteByYearAsync(int year);
        Task AddRangeAsync(IEnumerable<WeekAllocation> allocations); // A Seeder használja
    }
}