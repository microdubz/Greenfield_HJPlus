using Microsoft.EntityFrameworkCore;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Data;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HjPlus.Infrastructure.Repositories
{
    public class WorkLogRepository : IWorkLogRepository
    {
        private readonly AppDbContext _context;

        public WorkLogRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddRangeAsync(IEnumerable<WorkLog> logs)
        {
            await _context.WorkLogs.AddRangeAsync(logs);
            await _context.SaveChangesAsync();
        }

        public async Task<List<WorkLog>> GetByYearAndWeekAsync(int year, int week)
        {
            return await _context.WorkLogs
                .Include(w => w.Employee) // Hogy lássuk a nevet is
                .Where(w => w.Year == year && w.WeekNumber == week)
                .OrderBy(w => w.Employee.Name)
                .ToListAsync();
        }

        public async Task<List<WorkLog>> GetByEmployeeAsync(int employeeId)
        {
            return await _context.WorkLogs
                .Where(w => w.EmployeeId == employeeId)
                .OrderByDescending(w => w.Year).ThenByDescending(w => w.WeekNumber)
                .ToListAsync();
        }

        public async Task<List<WorkLog>> GetFilteredAsync(int year, int? week, int? employeeId)
        {
            var query = _context.WorkLogs
                .Include(w => w.Employee) // Kell a név a megjelenítéshez
                .Where(w => w.Year == year);

            if (week.HasValue)
            {
                query = query.Where(w => w.WeekNumber == week.Value);
            }

            if (employeeId.HasValue)
            {
                query = query.Where(w => w.EmployeeId == employeeId.Value);
            }

            return await query
                .OrderByDescending(w => w.WeekNumber)
                .ThenBy(w => w.Employee.Name)
                .ToListAsync();
        }

        public async Task UpdateAsync(WorkLog log)
        {
            _context.WorkLogs.Update(log);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(WorkLog log)
        {
            _context.WorkLogs.Remove(log);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> HasLogsForWeekAsync(int employeeId, int year, int week)
        {
            return await _context.WorkLogs
                .AnyAsync(w => w.EmployeeId == employeeId && w.Year == year && w.WeekNumber == week);
        }

        public async Task DeleteLogsForWeekAsync(int employeeId, int year, int week)
        {
            var logsToDelete = await _context.WorkLogs
                .Where(w => w.EmployeeId == employeeId && w.Year == year && w.WeekNumber == week)
                .ToListAsync();

            if (logsToDelete.Any())
            {
                _context.WorkLogs.RemoveRange(logsToDelete);
                await _context.SaveChangesAsync();
            }
        }
    }
}