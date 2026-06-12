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
    [Route("api/admin/audit-logs")]
    public class AdminAuditController : ControllerBase
    {
        private readonly FastfooddbContext _context;

        public AdminAuditController(FastfooddbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAuditLogs()
        {
            try
            {
                var logs = await _context.AuditLogs
                    .Include(l => l.User)
                    .OrderByDescending(l => l.Timestamp)
                    .Select(l => new
                    {
                        l.Id,
                        l.UserId,
                        l.Action,
                        l.TableName,
                        l.RecordId,
                        l.Timestamp,
                        User = l.User == null ? null : new
                        {
                            l.User.UserId,
                            l.User.Name,
                            l.User.Username,
                            l.User.Email,
                            Role = l.User.UserRoles.Select(ur => ur.Role.RoleName).FirstOrDefault() ?? "Customer"
                        }
                    })
                    .ToListAsync();

                return Ok(logs);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving audit logs.", error = ex.Message });
            }
        }
    }
}
