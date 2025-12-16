using System.Collections.Generic;
using System.Threading.Tasks;
using HjPlus.Core.Entities;

namespace HjPlus.Core.Interfaces
{
    public interface IExcelImportService
    {
        /// <summary>
        /// Beolvas egy heti jelentés Excel fájlt és WorkLog entitásokká alakítja.
        /// </summary>
        /// <param name="filePath">A fájl elérési útja</param>
        /// <param name="year">Év (pl. 2024)</param>
        /// <param name="weekNumber">Hét száma (pl. 12)</param>
        /// <param name="employeeId">A dolgozó ID-ja, akihez a jelentés tartozik</param>
        Task<List<WorkLog>> ParseWeeklyReportAsync(string filePath, int year, int weekNumber, int employeeId);

        //Tömeges importálás név-ID párosítással
        Task<List<WorkLog>> ParseMassiveHistoryAsync(string filePath, Dictionary<string, int> employeeMap);
    }
}