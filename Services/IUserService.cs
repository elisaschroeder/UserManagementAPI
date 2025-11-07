using UserManagementAPI.Models;

namespace UserManagementAPI.Services;

public interface IUserService
{
    Task<IEnumerable<User>> GetAllUsersAsync();
    Task<(IEnumerable<User> Users, int TotalCount)> GetUsersPagedAsync(int pageNumber, int pageSize);
    Task<User?> GetUserByIdAsync(int id);
    Task<(bool Success, User? User, string? ErrorMessage)> CreateUserAsync(User user);
    Task<(bool Success, User? User, string? ErrorMessage)> UpdateUserAsync(int id, User user);
    Task<bool> DeleteUserAsync(int id);
    Task<IEnumerable<User>> GetUsersByDepartmentAsync(string department);
}
