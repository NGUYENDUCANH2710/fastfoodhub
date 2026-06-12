using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FastFoodHubAPI.Controllers
{
    [ApiController]
    [Route("api/menu")]
    public class CustomerMenuController : ControllerBase
    {
        private readonly FastfooddbContext _context;
        private readonly IMemoryCache _cache;
        private readonly ILogger<CustomerMenuController> _logger;

        public CustomerMenuController(FastfooddbContext context, IMemoryCache cache, ILogger<CustomerMenuController> logger)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories()
        {
            _logger.LogInformation("Attempting to retrieve active menu categories.");
            try
            {
                const string cacheKey = "ActiveMenuCategories";
                if (!_cache.TryGetValue(cacheKey, out List<object>? categories))
                {
                    _logger.LogInformation("Cache miss. Querying categories from the database.");
                    var dbCategories = await _context.Categories
                        .AsNoTracking()
                        .Where(c => c.IsActive == true)
                        .Select(c => new
                        {
                            c.CategoryId,
                            c.Name,
                            c.ImageUrl,
                            c.IsActive,
                            c.CreatedDate
                        })
                        .ToListAsync();
                    
                    categories = dbCategories.Cast<object>().ToList();

                    var cacheEntryOptions = new MemoryCacheEntryOptions()
                        .SetSlidingExpiration(TimeSpan.FromMinutes(10))
                        .SetAbsoluteExpiration(TimeSpan.FromHours(1));

                    _cache.Set(cacheKey, categories, cacheEntryOptions);
                }
                else
                {
                    _logger.LogInformation("Cache hit. Returning cached menu categories.");
                }

                return Ok(categories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving menu categories.");
                return StatusCode(500, new { message = "An error occurred while retrieving categories.", error = ex.Message });
            }
        }

        [HttpGet("products")]
        public async Task<IActionResult> GetProducts(
            [FromQuery] string? searchKeyword,
            [FromQuery] int? categoryId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            _logger.LogInformation("Attempting to retrieve active products. Keyword={Keyword}, CategoryId={CategoryId}, Page={Page}, PageSize={PageSize}", 
                searchKeyword, categoryId, page, pageSize);

            try
            {
                // Optimized with AsNoTracking for read-only queries
                var query = _context.Products
                    .AsNoTracking()
                    .Where(p => p.IsActive == true);

                if (categoryId.HasValue)
                {
                    query = query.Where(p => p.CategoryId == categoryId.Value);
                }

                // Filter by name containing searchKeyword if provided
                if (!string.IsNullOrWhiteSpace(searchKeyword))
                {
                    query = query.Where(p => p.Name != null && p.Name.Contains(searchKeyword));
                }

                int totalItems = await query.CountAsync();
                int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

                var products = await query
                    .OrderByDescending(p => p.CreatedDate)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(p => new ProductDto
                    {
                        ProductId = p.ProductId,
                        Name = p.Name,
                        Description = p.Description,
                        Price = p.Price,
                        Quantity = p.Quantity,
                        ImageUrl = p.ImageUrl,
                        CategoryId = p.CategoryId,
                        CategoryName = p.Category != null ? p.Category.Name : null,
                        IsActive = p.IsActive,
                        CreatedDate = p.CreatedDate,
                        AverageRating = p.Reviews.Any() ? Math.Round(p.Reviews.Average(r => r.Rating), 1) : 0
                    })
                    .ToListAsync();

                _logger.LogInformation("Successfully retrieved {Count} products.", products.Count);

                return Ok(new
                {
                    items = products,
                    totalItems,
                    totalPages,
                    currentPage = page
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving products.");
                return StatusCode(500, new { message = "An error occurred while retrieving products.", error = ex.Message });
            }
        }
    }
}
