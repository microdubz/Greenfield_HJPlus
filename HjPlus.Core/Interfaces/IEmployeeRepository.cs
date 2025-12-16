using System.Collections.Generic;
using System.Threading.Tasks;
using HjPlus.Core.Entities;

namespace HjPlus.Core.Interfaces
{
    public interface IEmployeeRepository
    {
        Task<Employee?> GetByNameAsync(string name);

        // Ez marad a Dashboardnak (szűrt lista)
        Task<List<Employee>> GetAllActiveAsync();

        // Ez kell a Managernek és az Importálásnak (teljes lista)
        Task<List<Employee>> GetAllAsync();

        Task AddAsync(Employee employee);
        Task UpdateAsync(Employee employee);
    }
}