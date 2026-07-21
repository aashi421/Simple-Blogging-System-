using System;
using System.Threading.Tasks;
using BloggingSystem.Models;
using BloggingSystem.Models.Dtos;

namespace BloggingSystem.Services
{
    public interface IBlogService
    {
        Task<PagedResult<Blog>> GetBlogsAsync(string? search, Guid? categoryId, int page, int pageSize);
        Task<Blog?> GetByIdAsync(Guid id);
        Task<Blog> CreateAsync(BlogUpsertDto dto, Guid authorId, string authorName, string? imagePath);
        Task<Blog?> UpdateAsync(Guid id, BlogUpsertDto dto, string? imagePath);
        Task<bool> DeleteAsync(Guid id);
        Task SeedBlogsAsync();
    }
}
