using System.Collections.Concurrent;
using UserManagementAPI.Models;

namespace UserManagementAPI.Services;

public class UserService : IUserService
{
    // Optimized data structures for better performance
    private readonly ConcurrentDictionary<int, User> _usersById = new();
    private readonly ConcurrentDictionary<string, int> _emailToIdIndex = new();
    private readonly object _lock = new();
    private int _nextId = 1;

    public UserService()
    {
        // Seed with sample data
        var seedUsers = new[]
        {
            new User
            {
                Id = _nextId++,
                FirstName = "John",
                LastName = "Doe",
                Email = "john.doe@company.com",
                Department = "IT",
                Position = "Software Developer",
                HireDate = new DateTime(2020, 1, 15),
                PhoneNumber = "555-0101",
                IsActive = true
            },
            new User
            {
                Id = _nextId++,
                FirstName = "Jane",
                LastName = "Smith",
                Email = "jane.smith@company.com",
                Department = "HR",
                Position = "HR Manager",
                HireDate = new DateTime(2019, 3, 20),
                PhoneNumber = "555-0102",
                IsActive = true
            },
            new User
            {
                Id = _nextId++,
                FirstName = "Bob",
                LastName = "Johnson",
                Email = "bob.johnson@company.com",
                Department = "IT",
                Position = "System Administrator",
                HireDate = new DateTime(2021, 6, 10),
                PhoneNumber = "555-0103",
                IsActive = true
            }
        };

        foreach (var user in seedUsers)
        {
            _usersById[user.Id] = user;
            _emailToIdIndex[user.Email.ToLowerInvariant()] = user.Id;
        }
    }

    public Task<IEnumerable<User>> GetAllUsersAsync()
    {
        try
        {
            // Return values directly from dictionary - O(1) to get collection
            var users = _usersById.Values.ToList();
            return Task.FromResult<IEnumerable<User>>(users);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Error retrieving all users", ex);
        }
    }

    public Task<(IEnumerable<User> Users, int TotalCount)> GetUsersPagedAsync(int pageNumber, int pageSize)
    {
        try
        {
            if (pageNumber < 1)
            {
                throw new ArgumentException("Page number must be greater than zero", nameof(pageNumber));
            }

            if (pageSize < 1 || pageSize > 100)
            {
                throw new ArgumentException("Page size must be between 1 and 100", nameof(pageSize));
            }

            var allUsers = _usersById.Values;
            var totalCount = allUsers.Count;

            // Efficient pagination: skip and take only what's needed
            var pagedUsers = allUsers
                .OrderBy(u => u.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return Task.FromResult<(IEnumerable<User>, int)>((pagedUsers, totalCount));
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Error retrieving paged users", ex);
        }
    }

    public Task<User?> GetUserByIdAsync(int id)
    {
        try
        {
            if (id <= 0)
            {
                throw new ArgumentException("User ID must be greater than zero", nameof(id));
            }

            // O(1) lookup using dictionary
            _usersById.TryGetValue(id, out var user);
            return Task.FromResult(user);
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error retrieving user with ID {id}", ex);
        }
    }

    public Task<(bool Success, User? User, string? ErrorMessage)> CreateUserAsync(User user)
    {
        try
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user), "User cannot be null");
            }

            // O(1) lookup using email index
            var emailKey = user.Email.ToLowerInvariant();
            if (_emailToIdIndex.ContainsKey(emailKey))
            {
                return Task.FromResult<(bool, User?, string?)>((false, null, 
                    $"A user with email '{user.Email}' already exists"));
            }

            lock (_lock)
            {
                user.Id = _nextId++;
                _usersById[user.Id] = user;
                _emailToIdIndex[emailKey] = user.Id;
            }

            return Task.FromResult<(bool, User?, string?)>((true, user, null));
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Error creating user", ex);
        }
    }

    public Task<(bool Success, User? User, string? ErrorMessage)> UpdateUserAsync(int id, User user)
    {
        try
        {
            if (id <= 0)
            {
                throw new ArgumentException("User ID must be greater than zero", nameof(id));
            }

            if (user == null)
            {
                throw new ArgumentNullException(nameof(user), "User cannot be null");
            }

            // O(1) lookup using dictionary
            if (!_usersById.TryGetValue(id, out var existingUser))
            {
                return Task.FromResult<(bool, User?, string?)>((false, null, 
                    $"User with ID {id} not found"));
            }

            // Verify that either firstName or lastName matches
            bool nameMatches = existingUser.FirstName.Equals(user.FirstName, StringComparison.OrdinalIgnoreCase) ||
                              existingUser.LastName.Equals(user.LastName, StringComparison.OrdinalIgnoreCase);
            
            if (!nameMatches)
            {
                return Task.FromResult<(bool, User?, string?)>((false, null, 
                    "First name or last name must match the existing user record for security verification"));
            }

            lock (_lock)
            {
                // Remove old email index if email changed
                if (!existingUser.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase))
                {
                    _emailToIdIndex.TryRemove(existingUser.Email.ToLowerInvariant(), out _);
                    _emailToIdIndex[user.Email.ToLowerInvariant()] = id;
                }

                existingUser.FirstName = user.FirstName;
                existingUser.LastName = user.LastName;
                existingUser.Email = user.Email;
                existingUser.Department = user.Department;
                existingUser.Position = user.Position;
                existingUser.HireDate = user.HireDate;
                existingUser.IsActive = user.IsActive;
                existingUser.PhoneNumber = user.PhoneNumber;
            }

            return Task.FromResult<(bool, User?, string?)>((true, existingUser, null));
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error updating user with ID {id}", ex);
        }
    }

    public Task<bool> DeleteUserAsync(int id)
    {
        try
        {
            if (id <= 0)
            {
                throw new ArgumentException("User ID must be greater than zero", nameof(id));
            }

            // O(1) lookup and removal using dictionary
            if (!_usersById.TryRemove(id, out var user))
            {
                return Task.FromResult(false);
            }

            // Also remove from email index
            _emailToIdIndex.TryRemove(user.Email.ToLowerInvariant(), out _);
            
            return Task.FromResult(true);
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error deleting user with ID {id}", ex);
        }
    }

    public Task<IEnumerable<User>> GetUsersByDepartmentAsync(string department)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(department))
            {
                throw new ArgumentException("Department cannot be null or empty", nameof(department));
            }

            // Optimized: Use Values directly and filter efficiently
            var users = _usersById.Values
                .Where(u => u.Department.Equals(department, StringComparison.OrdinalIgnoreCase))
                .ToList(); // Materialize to avoid multiple enumerations
            
            return Task.FromResult<IEnumerable<User>>(users);
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error retrieving users from department {department}", ex);
        }
    }
}
