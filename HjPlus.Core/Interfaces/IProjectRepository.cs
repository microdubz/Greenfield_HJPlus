using System.Collections.Generic;
using System.Threading.Tasks;
using HjPlus.Core.Entities;

namespace HjPlus.Core.Interfaces
{
    public interface IProjectRepository
    {
        Task<List<Project>> GetAllAsync();

        // Ez volt eddig a bővített, ez marad:
        Task<List<Project>> GetAllWithCodesAsync();

        // --- EZ HIÁNYZOTT: ---
        Task<Project?> GetByIdAsync(int id);
        // ---------------------

        Task AddAsync(Project project);
        Task UpdateAsync(Project project);
        Task DeleteAsync(Project project);
    }
}