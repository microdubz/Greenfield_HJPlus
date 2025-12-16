using System.Collections.Generic;
using System.Threading.Tasks;
using HjPlus.Core.Entities;

namespace HjPlus.Core.Interfaces
{
    public interface ISpecialDateRepository
    {
        Task<List<SpecialDate>> GetByYearAsync(int year);
        Task AddAsync(SpecialDate specialDate);
        Task DeleteAsync(SpecialDate specialDate);
    }
}