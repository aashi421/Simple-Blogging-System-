using System;
using System.Threading.Tasks;
using BloggingSystem.Models;
using BloggingSystem.Models.Dtos;

namespace BloggingSystem.Services
{
    public interface IAuthService
    {
        Task<User?> RegisterAsync(RegisterDto dto);
        Task<string?> LoginAsync(LoginDto dto); // Returns JWT Token
        Task<User?> GetUserByIdAsync(Guid id);
        Task SeedAdminAsync(); // Helper to seed default admin on startup
    }
}
