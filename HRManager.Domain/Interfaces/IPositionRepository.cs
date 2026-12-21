using HRManager.Domain.Entities;

namespace HRManager.Domain.Interfaces;

public interface IPositionRepository
{
    Task<Position?> GetByIdAsync(Guid id);
    Task<IEnumerable<Position>> GetAllAsync();
    Task AddAsync(Position position);
    Task UpdateAsync(Position position);
    Task RemoveAsync(Guid id);
}
