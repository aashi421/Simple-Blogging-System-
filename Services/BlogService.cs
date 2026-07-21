using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BloggingSystem.Models;
using BloggingSystem.Models.Dtos;

namespace BloggingSystem.Services
{
    public class BlogService : IBlogService
    {
        private readonly IJsonStorageService _storageService;
        private readonly ICategoryService _categoryService;
        private const string BlogsFile = "blogs.json";

        public BlogService(IJsonStorageService storageService, ICategoryService categoryService)
        {
            _storageService = storageService;
            _categoryService = categoryService;
        }

        public async Task<PagedResult<Blog>> GetBlogsAsync(string? search, Guid? categoryId, int page, int pageSize)
        {
            var blogs = await _storageService.LoadAsync<Blog>(BlogsFile);
            var query = blogs.AsQueryable();

            // Apply search filter (title or content)
            if (!string.IsNullOrWhiteSpace(search))
            {
                string searchLower = search.ToLower().Trim();
                query = query.Where(b => b.Title.ToLower().Contains(searchLower) || 
                                         b.Content.ToLower().Contains(searchLower));
            }

            // Apply category filter
            if (categoryId.HasValue && categoryId.Value != Guid.Empty)
            {
                query = query.Where(b => b.CategoryId == categoryId.Value);
            }

            // Order by newest first
            var orderedBlogs = query.OrderByDescending(b => b.CreatedAt).ToList();

            // Perform pagination
            int totalCount = orderedBlogs.Count;
            var items = orderedBlogs
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new PagedResult<Blog>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize
            };
        }

        public async Task<Blog?> GetByIdAsync(Guid id)
        {
            var blogs = await _storageService.LoadAsync<Blog>(BlogsFile);
            return blogs.FirstOrDefault(b => b.Id == id);
        }

        public async Task<Blog> CreateAsync(BlogUpsertDto dto, Guid authorId, string authorName, string? imagePath)
        {
            var blogs = await _storageService.LoadAsync<Blog>(BlogsFile);
            var category = await _categoryService.GetByIdAsync(dto.CategoryId);

            var newBlog = new Blog
            {
                Id = Guid.NewGuid(),
                Title = dto.Title.Trim(),
                Content = dto.Content,
                ImagePath = imagePath ?? "/uploads/default-blog.svg",
                CategoryId = dto.CategoryId,
                CategoryName = category?.Name ?? "General",
                AuthorId = authorId,
                AuthorName = authorName,
                CreatedAt = DateTime.UtcNow,
                ReadingTime = CalculateReadingTime(dto.Content)
            };

            blogs.Add(newBlog);
            await _storageService.SaveAsync(BlogsFile, blogs);
            return newBlog;
        }

        public async Task<Blog?> UpdateAsync(Guid id, BlogUpsertDto dto, string? imagePath)
        {
            var blogs = await _storageService.LoadAsync<Blog>(BlogsFile);
            var blog = blogs.FirstOrDefault(b => b.Id == id);

            if (blog == null)
            {
                return null;
            }

            var category = await _categoryService.GetByIdAsync(dto.CategoryId);

            blog.Title = dto.Title.Trim();
            blog.Content = dto.Content;
            blog.CategoryId = dto.CategoryId;
            blog.CategoryName = category?.Name ?? "General";
            blog.ReadingTime = CalculateReadingTime(dto.Content);

            if (!string.IsNullOrEmpty(imagePath))
            {
                blog.ImagePath = imagePath;
            }

            await _storageService.SaveAsync(BlogsFile, blogs);
            return blog;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var blogs = await _storageService.LoadAsync<Blog>(BlogsFile);
            var blog = blogs.FirstOrDefault(b => b.Id == id);

            if (blog == null)
            {
                return false;
            }

            blogs.Remove(blog);
            await _storageService.SaveAsync(BlogsFile, blogs);
            return true;
        }

        public async Task SeedBlogsAsync()
        {
            var blogs = await _storageService.LoadAsync<Blog>(BlogsFile);

            if (!blogs.Any())
            {
                var seedBlogs = new List<Blog>
                {
                    new Blog
                    {
                        Id = Guid.NewGuid(),
                        Title = "Getting Started with ASP.NET Core & Web APIs",
                        Content = "ASP.NET Core is a cross-platform, high-performance, open-source framework for building modern, cloud-enabled, Internet-connected apps.\n\nIn this tutorial, we will explore the core features of ASP.NET Core, such as Dependency Injection, Middleware architectures, Routing, and Controllers. We will build a lightweight REST API that serves data and handles HTTP requests. This serves as an excellent foundation for any full-stack application.",
                        ImagePath = "/uploads/seed-aspnet.svg",
                        CategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111"), // Technology
                        CategoryName = "Technology",
                        AuthorId = Guid.Empty,
                        AuthorName = "System Administrator",
                        CreatedAt = DateTime.UtcNow.AddDays(-5),
                        ReadingTime = 3
                    },
                    new Blog
                    {
                        Id = Guid.NewGuid(),
                        Title = "Mastering Modern CSS Grid and Flexbox layouts",
                        Content = "Creating responsive layouts on the modern web doesn't require massive frameworks. By mastering CSS Grid and Flexbox, you can build intricate, fluid layouts that adapt to any screen size.\n\nFlexbox is excellent for one-dimensional layouts (a row or a column), while CSS Grid is perfect for two-dimensional grids. Combining these two utilities gives you full control over responsiveness, spacing, alignment, and responsiveness without adding unnecessary DOM nodes.",
                        ImagePath = "/uploads/seed-css.svg",
                        CategoryId = Guid.Parse("44444444-4444-4444-4444-444444444444"), // Design
                        CategoryName = "Design",
                        AuthorId = Guid.Empty,
                        AuthorName = "System Administrator",
                        CreatedAt = DateTime.UtcNow.AddDays(-3),
                        ReadingTime = 4
                    },
                    new Blog
                    {
                        Id = Guid.NewGuid(),
                        Title = "10 Tips for a Healthier and Balanced Work-Life Routine",
                        Content = "With remote work becoming standard, separating work and personal life has become harder than ever. Maintaining a healthy boundary is crucial for long-term productivity and mental wellness.\n\n1. Set clear working hours.\n2. Dedicate a specific, ergonomic workspace.\n3. Take brief physical breaks every hour.\n4. Stay hydrated.\n5. Unplug from notifications post-work hours. Cultivating these small habits will prevent burnout and boost focus.",
                        ImagePath = "/uploads/seed-lifestyle.svg",
                        CategoryId = Guid.Parse("22222222-2222-2222-2222-222222222222"), // Lifestyle
                        CategoryName = "Lifestyle",
                        AuthorId = Guid.Empty,
                        AuthorName = "System Administrator",
                        CreatedAt = DateTime.UtcNow.AddDays(-1),
                        ReadingTime = 2
                    }
                };

                await _storageService.SaveAsync(BlogsFile, seedBlogs);
                Console.WriteLine("Seeded default blog posts.");
            }
        }

        private static int CalculateReadingTime(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return 1;
            }

            int wordCount = content.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
            int wordsPerMinute = 200; // Average reading speed
            return (int)Math.Ceiling((double)wordCount / wordsPerMinute);
        }
    }
}
