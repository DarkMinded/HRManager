using GestaoRH.Domain.Entities;

namespace GestaoRH.Domain.Interfaces;

public interface IPositionRepository
{
    Task<Position?> GetByIdAsync(long id);
    Task<IEnumerable<Position>> GetAllAsync();
    Task AddAsync(Position position);
    Task UpdateAsync(Position position);
    Task RemoveAsync(long id);
}
