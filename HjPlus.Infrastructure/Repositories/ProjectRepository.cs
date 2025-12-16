using Microsoft.EntityFrameworkCore;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Data;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HjPlus.Infrastructure.Repositories
{
    public class ProjectRepository : IProjectRepository
    {
        private readonly AppDbContext _context;

        public ProjectRepository(AppDbContext context)
        {
            _context = context;
        }

        // 1. Alap lista lekérdezés
        public async Task<List<Project>> GetAllAsync()
        {
            return await _context.Projects.ToListAsync();
        }

        // 2. Bővített lista (Mindent betölt: Kódok, Terv, Dokuk)
        public async Task<List<Project>> GetAllWithCodesAsync()
        {
            return await _context.Projects
                .Include(p => p.TopicCodes)
                .Include(p => p.HourBudgets) // Terv
                .Include(p => p.Documents)   // Dokumentumok
                .Include(p => p.DefaultCostCenter) // Alapértelmezett költséghely
                .ToListAsync();
        }

        // 3. Egy elem lekérdezése ID alapján (EZ HIÁNYZOTT!)
        public async Task<Project?> GetByIdAsync(int id)
        {
            return await _context.Projects
                .Include(p => p.TopicCodes)
                .Include(p => p.HourBudgets)
                .Include(p => p.Documents)
                .Include(p => p.DefaultCostCenter)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        // --- Módosító műveletek ---

        public async Task AddAsync(Project project)
        {
            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Project project)
        {
            _context.Projects.Update(project);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Project project)
        {
            _context.Projects.Remove(project);
            await _context.SaveChangesAsync();
        }
    }
}