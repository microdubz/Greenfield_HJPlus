using Microsoft.EntityFrameworkCore;
using HjPlus.Core.Entities;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Data;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HjPlus.Infrastructure.Repositories
{
    public class SpecialDateRepository : ISpecialDateRepository
    {
        private readonly AppDbContext _context;

        public SpecialDateRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<SpecialDate>> GetByYearAsync(int year)
        {
            // JAVÍTVA: Közvetlen évszám összehasonlítás (EF Core lefordítja SQLite-ra)
            // Ez biztosabban megtalálja az adatokat, mint a dátum tartomány összehasonlítás
            return await _context.SpecialDates
                .Where(d => d.Date.Year == year)
                .OrderBy(d => d.Date)
                .ToListAsync();
        }

        public async Task AddAsync(SpecialDate specialDate)
        {
            _context.SpecialDates.Add(specialDate);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(SpecialDate specialDate)
        {
            _context.SpecialDates.Remove(specialDate);
            await _context.SaveChangesAsync();
        }
    }
}