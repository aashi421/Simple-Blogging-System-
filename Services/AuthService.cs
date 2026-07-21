using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using BloggingSystem.Models;
using BloggingSystem.Models.Dtos;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace BloggingSystem.Services
{
    public class AuthService : IAuthService
    {
        private readonly IJsonStorageService _storageService;
        private readonly IConfiguration _configuration;
        private const string UsersFile = "users.json";

        public AuthService(IJsonStorageService storageService, IConfiguration configuration)
        {
            _storageService = storageService;
            _configuration = configuration;
        }

        public async Task<User?> RegisterAsync(RegisterDto dto)
        {
            var users = await _storageService.LoadAsync<User>(UsersFile);

            // Check if user already exists (by username or email)
            if (users.Any(u => u.Username.Equals(dto.Username, StringComparison.OrdinalIgnoreCase) || 
                            u.Email.Equals(dto.Email, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            var newUser = new User
            {
                Id = Guid.NewGuid(),
                Username = dto.Username.Trim(),
                Email = dto.Email.Trim().ToLower(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = "User", // Defaults to standard User
                CreatedAt = DateTime.UtcNow
            };

            users.Add(newUser);
            await _storageService.SaveAsync(UsersFile, users);
            return newUser;
        }

        public async Task<string?> LoginAsync(LoginDto dto)
        {
            var users = await _storageService.LoadAsync<User>(UsersFile);
            var user = users.FirstOrDefault(u => 
                u.Username.Equals(dto.UsernameOrEmail, StringComparison.OrdinalIgnoreCase) || 
                u.Email.Equals(dto.UsernameOrEmail, StringComparison.OrdinalIgnoreCase));

            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                return null;
            }

            return GenerateJwtToken(user);
        }

        public async Task<User?> GetUserByIdAsync(Guid id)
        {
            var users = await _storageService.LoadAsync<User>(UsersFile);
            return users.FirstOrDefault(u => u.Id == id);
        }

        public async Task SeedAdminAsync()
        {
            var users = await _storageService.LoadAsync<User>(UsersFile);
            
            // Check if an admin exists
            if (!users.Any(u => u.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase)))
            {
                var adminUser = new User
                {
                    Id = Guid.NewGuid(),
                    Username = "admin",
                    Email = "admin@blog.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                    Role = "Admin",
                    CreatedAt = DateTime.UtcNow
                };
                
                users.Add(adminUser);
                await _storageService.SaveAsync(UsersFile, users);
                Console.WriteLine("Seeded default admin user (admin / Admin123!)");
            }
        }

        private string GenerateJwtToken(User user)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            string secretKey = jwtSettings["Key"] ?? "SuperSecretBloggingSystemKey12345678";
            string issuer = jwtSettings["Issuer"] ?? "BloggingSystem";
            string audience = jwtSettings["Audience"] ?? "BloggingSystem";
            int expireDays = int.TryParse(jwtSettings["ExpireDays"], out int days) ? days : 7;

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(expireDays),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
