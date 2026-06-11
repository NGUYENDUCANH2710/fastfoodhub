using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FastFoodHubAPI.Models;

namespace FastFoodHubAPI.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/report")]
    public class ReportController : ControllerBase
    {
        private readonly FastfooddbContext _context;

        public ReportController(FastfooddbContext context)
        {
            _context = context;
        }

        [HttpGet("revenue")]
        public async Task<IActionResult> GetRevenueReport()
        {
            try
            {
                // Fetch completed orders with product information to ensure price calculation
                var completedOrders = await _context.Orders
                    .Include(o => o.Product)
                    .Where(o => o.Status == "Completed" && o.OrderDate.HasValue)
                    .ToListAsync();

                // Group in memory to avoid MySQL date/time translation and calculation limitations in EF Core
                var dailyRevenue = completedOrders
                    .GroupBy(o => o.OrderDate!.Value.Date)
                    .Select(g => new
                    {
                        date = g.Key,
                        totalRevenue = g.Sum(o => (o.Quantity ?? 0) * (o.Product?.Price ?? 0))
                    })
                    .OrderBy(r => r.date)
                    .ToList();

                return Ok(dailyRevenue);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while generating the revenue report.", error = ex.Message });
            }
        }
    }
}
