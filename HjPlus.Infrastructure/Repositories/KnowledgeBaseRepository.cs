using Microsoft.EntityFrameworkCore;
using HjPlus.Core.Entities;
using HjPlus.Infrastructure.Data;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HjPlus.Infrastructure.Repositories
{
    public class KnowledgeBaseRepository
    {
        private readonly AppDbContext _context;

        public KnowledgeBaseRepository(AppDbContext context)
        {
            _context = context;
        }

        // --- OLVASÁS ---
        public async Task<List<ActivityDefinition>> GetActivitiesAsync()
        {
            return await _context.ActivityDefinitions.ToListAsync();
        }

        public async Task<List<ProjectComponent>> GetComponentsAsync()
        {
            return await _context.ProjectComponents.ToListAsync();
        }

        // --- TEVÉKENYSÉG (YY) MŰVELETEK ---
        public async Task AddActivityAsync(ActivityDefinition entity)
        {
            _context.ActivityDefinitions.Add(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateActivityAsync(ActivityDefinition entity)
        {
            _context.ActivityDefinitions.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteActivityAsync(ActivityDefinition entity)
        {
            _context.ActivityDefinitions.Remove(entity);
            await _context.SaveChangesAsync();
        }

        // --- RÉSZEGYSÉG (XXX-ZZ) MŰVELETEK ---
        public async Task AddComponentAsync(ProjectComponent entity)
        {
            _context.ProjectComponents.Add(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateComponentAsync(ProjectComponent entity)
        {
            _context.ProjectComponents.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteComponentAsync(ProjectComponent entity)
        {
            _context.ProjectComponents.Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}