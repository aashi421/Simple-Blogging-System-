using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BloggingSystem.Models;
using BloggingSystem.Models.Dtos;

namespace BloggingSystem.Services
{
    public interface ICategoryService
    {
        Task<List<Category>> GetAllAsync();
        Task<Category?> GetByIdAsync(Guid id);
        Task<Category> CreateAsync(CategoryUpsertDto dto);
        Task<Category?> UpdateAsync(Guid id, CategoryUpsertDto dto);
        Task<bool> DeleteAsync(Guid id);
        Task SeedCategoriesAsync();
    }
}
