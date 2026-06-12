using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs;

namespace FastFoodHubAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/user/profile")]
    public class UserController : ControllerBase
    {
        private readonly FastfooddbContext _context;

        public UserController(FastfooddbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetProfile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return NotFound(new { message = "User profile not found." });
                }

                var rolesList = await _context.UserRoles
                    .Where(ur => ur.UserId == user.UserId)
                    .Select(ur => ur.Role.RoleName)
                    .ToListAsync();
                string userRoleName = string.Join(", ", rolesList);
                if (string.IsNullOrEmpty(userRoleName))
                {
                    userRoleName = "Customer";
                }

                var userDto = new UserDto
                {
                    UserId = user.UserId,
                    Name = user.Name,
                    Username = user.Username,
                    Email = user.Email,
                    Mobile = user.Mobile,
                    Address = user.Address,
                    PostCode = user.PostCode,
                    CreatedDate = user.CreatedDate,
                    Role = userRoleName
                };

                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving your profile.", error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> UpdateProfile([FromBody] UserProfileUpdateDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return NotFound(new { message = "User profile not found." });
                }

                // Update fields
                user.Name = request.Name;
                user.Address = request.Address;
                user.Mobile = request.Mobile;
                user.PostCode = request.PostCode;

                // Hash password if a new password is provided
                if (!string.IsNullOrWhiteSpace(request.Password))
                {
                    user.Password = BCrypt.Net.BCrypt.HashPassword(request.Password);
                }

                await _context.SaveChangesAsync();

                var rolesList = await _context.UserRoles
                    .Where(ur => ur.UserId == user.UserId)
                    .Select(ur => ur.Role.RoleName)
                    .ToListAsync();
                string userRoleName = string.Join(", ", rolesList);
                if (string.IsNullOrEmpty(userRoleName))
                {
                    userRoleName = "Customer";
                }

                var userDto = new UserDto
                {
                    UserId = user.UserId,
                    Name = user.Name,
                    Username = user.Username,
                    Email = user.Email,
                    Mobile = user.Mobile,
                    Address = user.Address,
                    PostCode = user.PostCode,
                    CreatedDate = user.CreatedDate,
                    Role = userRoleName
                };

                return Ok(new { message = "Profile updated successfully.", profile = userDto });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while updating your profile.", error = ex.Message });
            }
        }
    }
}
