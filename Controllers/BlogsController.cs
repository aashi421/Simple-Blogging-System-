using System;
using System.IO;
using System.Security.Claims;
using System.Threading.Tasks;
using BloggingSystem.Models.Dtos;
using BloggingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace BloggingSystem.Controllers
{
    [ApiController]
    [Route("api/blogs")]
    public class BlogsController : ControllerBase
    {
        private readonly IBlogService _blogService;
        private readonly IWebHostEnvironment _env;

        public BlogsController(IBlogService blogService, IWebHostEnvironment env)
        {
            _blogService = blogService;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> GetBlogs(
            [FromQuery] string? search,
            [FromQuery] Guid? categoryId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 6)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 6;

                var result = await _blogService.GetBlogsAsync(search, categoryId, page, pageSize);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error loading blogs.", details = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            try
            {
                var blog = await _blogService.GetByIdAsync(id);
                if (blog == null)
                {
                    return NotFound(new { message = "Blog post not found." });
                }
                return Ok(blog);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error loading blog post.", details = ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromForm] BlogUpsertDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                var usernameClaim = User.FindFirst(ClaimTypes.Name);
                Guid authorId = userIdClaim != null && Guid.TryParse(userIdClaim.Value, out Guid parsedId) ? parsedId : Guid.Empty;
                string authorName = usernameClaim?.Value ?? "Admin";

                // Handle Image Upload
                string? imagePath = null;
                if (dto.ImageFile != null && dto.ImageFile.Length > 0)
                {
                    imagePath = await SaveImageAsync(dto.ImageFile);
                }

                var blog = await _blogService.CreateAsync(dto, authorId, authorName, imagePath);
                return CreatedAtAction(nameof(GetById), new { id = blog.Id }, blog);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error creating blog post.", details = ex.Message });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(Guid id, [FromForm] BlogUpsertDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                // Handle Image Upload if a new file is provided
                string? imagePath = null;
                if (dto.ImageFile != null && dto.ImageFile.Length > 0)
                {
                    imagePath = await SaveImageAsync(dto.ImageFile);
                }

                var blog = await _blogService.UpdateAsync(id, dto, imagePath);
                if (blog == null)
                {
                    return NotFound(new { message = "Blog post not found." });
                }

                return Ok(blog);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error updating blog post.", details = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                // Optionally delete the image file from uploads folder if it's not a seed image
                var blog = await _blogService.GetByIdAsync(id);
                if (blog != null && !string.IsNullOrEmpty(blog.ImagePath) && !blog.ImagePath.Contains("seed-"))
                {
                    string rootPath = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
                    string filePath = Path.Combine(rootPath, blog.ImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                    {
                        try
                        {
                            System.IO.File.Delete(filePath);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Could not delete image file: {ex.Message}");
                        }
                    }
                }

                var result = await _blogService.DeleteAsync(id);
                if (!result)
                {
                    return NotFound(new { message = "Blog post not found." });
                }

                return Ok(new { message = "Blog post deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error deleting blog post.", details = ex.Message });
            }
        }

        [HttpGet("stats")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetStats([FromServices] ICategoryService categoryService, [FromServices] IJsonStorageService storageService)
        {
            try
            {
                var blogs = await _blogService.GetBlogsAsync(null, null, 1, 1);
                var categories = await categoryService.GetAllAsync();
                var users = await storageService.LoadAsync<BloggingSystem.Models.User>("users.json");
                return Ok(new
                {
                    blogsCount = blogs.TotalCount,
                    categoriesCount = categories.Count,
                    usersCount = users.Count
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error loading stats.", details = ex.Message });
            }
        }

        private async Task<string> SaveImageAsync(Microsoft.AspNetCore.Http.IFormFile file)
        {
            string rootPath = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            string uploadsFolder = Path.Combine(rootPath, "uploads");

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            // Create a unique filename
            string fileExtension = Path.GetExtension(file.FileName);
            string uniqueFileName = Guid.NewGuid().ToString() + fileExtension;
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return $"/uploads/{uniqueFileName}";
        }
    }
}
