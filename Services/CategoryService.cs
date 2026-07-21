using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BloggingSystem.Models;
using BloggingSystem.Models.Dtos;

namespace BloggingSystem.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly IJsonStorageService _storageService;
        private const string CategoriesFile = "categories.json";

        public CategoryService(IJsonStorageService storageService)
        {
            _storageService = storageService;
        }

        public async Task<List<Category>> GetAllAsync()
        {
            var categories = await _storageService.LoadAsync<Category>(CategoriesFile);
            return categories.OrderBy(c => c.Name).ToList();
        }

        public async Task<Category?> GetByIdAsync(Guid id)
        {
            var categories = await _storageService.LoadAsync<Category>(CategoriesFile);
            return categories.FirstOrDefault(c => c.Id == id);
        }

        public async Task<Category> CreateAsync(CategoryUpsertDto dto)
        {
            var categories = await _storageService.LoadAsync<Category>(CategoriesFile);
            
            var newCategory = new Category
            {
                Id = Guid.NewGuid(),
                Name = dto.Name.Trim(),
                Description = dto.Description.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            categories.Add(newCategory);
            await _storageService.SaveAsync(CategoriesFile, categories);
            return newCategory;
        }

        public async Task<Category?> UpdateAsync(Guid id, CategoryUpsertDto dto)
        {
            var categories = await _storageService.LoadAsync<Category>(CategoriesFile);
            var category = categories.FirstOrDefault(c => c.Id == id);
            
            if (category == null)
            {
                return null;
            }

            category.Name = dto.Name.Trim();
            category.Description = dto.Description.Trim();

            await _storageService.SaveAsync(CategoriesFile, categories);
            return category;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var categories = await _storageService.LoadAsync<Category>(CategoriesFile);
            var category = categories.FirstOrDefault(c => c.Id == id);
            
            if (category == null)
            {
                return false;
            }

            categories.Remove(category);
            await _storageService.SaveAsync(CategoriesFile, categories);
            return true;
        }

        public async Task SeedCategoriesAsync()
        {
            var categories = await _storageService.LoadAsync<Category>(CategoriesFile);
            
            if (!categories.Any())
            {
                var seedCategories = new List<Category>
                {
                    new Category { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), Name = "Technology", Description = "Programming, AI, gadget reviews, and web development news.", CreatedAt = DateTime.UtcNow },
                    new Category { Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), Name = "Lifestyle", Description = "Health, fitness, travel stories, and general wellness tips.", CreatedAt = DateTime.UtcNow },
                    new Category { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), Name = "Education", Description = "Tutorials, career guidance, and academic topics.", CreatedAt = DateTime.UtcNow },
                    new Category { Id = Guid.Parse("44444444-4444-4444-4444-444444444444"), Name = "Design", Description = "UI/UX, graphic design trends, and design system resources.", CreatedAt = DateTime.UtcNow }
                };

                await _storageService.SaveAsync(CategoriesFile, seedCategories);
                Console.WriteLine("Seeded default categories.");
            }
        }
    }
}
