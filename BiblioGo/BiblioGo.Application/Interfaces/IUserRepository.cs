using BiblioGo.Domain.Entities;
using BiblioGo.Domain.Enums;

namespace BiblioGo.Application.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> FindByEmailAsync(string email);
        Task<User?> FindByIdAsync(int id);
        Task<User> AddAsync(User user);
        Task UpdateAsync(User user);

        // Адміністрування, use case 5: усі користувачі з вказаною роллю (разом з їхньою філією), за прізвищем
        Task<IReadOnlyList<User>> GetByRoleAsync(UserRole role, CancellationToken cancellationToken = default);
    }
}
