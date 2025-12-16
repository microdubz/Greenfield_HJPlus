using System.Collections.Generic;
using System.Threading.Tasks;
using HjPlus.Core.Entities;

namespace HjPlus.Core.Interfaces
{
    public interface IWorkLogRepository
    {
        Task AddRangeAsync(IEnumerable<WorkLog> logs);
        Task<List<WorkLog>> GetByYearAndWeekAsync(int year, int week);
        Task<List<WorkLog>> GetByEmployeeAsync(int employeeId);

        //Keresés szűrőkkel (Év, Hét, Dolgozó)
        Task<List<WorkLog>> GetFilteredAsync(int year, int? week, int? employeeId);

        //Módosítás és Törlés
        Task UpdateAsync(WorkLog log);
        Task DeleteAsync(WorkLog log);

        // ÚJ: Ellenőrzi, van-e adat az adott embernek az adott héten
        Task<bool> HasLogsForWeekAsync(int employeeId, int year, int week);

        // ÚJ: Törli az adott ember adott heti bejegyzéseit
        Task DeleteLogsForWeekAsync(int employeeId, int year, int week);
    }
}