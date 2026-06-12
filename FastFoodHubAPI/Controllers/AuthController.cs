using System;
using System.Collections.Generic;
using System.Linq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs;
using FastFoodHubAPI.Services;

namespace FastFoodHubAPI.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly FastfooddbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;

        public AuthController(FastfooddbContext context, IConfiguration configuration, IEmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDTO request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                // Check if Username or Email already exists
                var isUsernameExists = await _context.Users.AnyAsync(u => u.Username == request.Username);
                if (isUsernameExists)
                {
                    return BadRequest(new { message = "Username already exists." });
                }

                var isEmailExists = await _context.Users.AnyAsync(u => u.Email == request.Email);
                if (isEmailExists)
                {
                    return BadRequest(new { message = "Email already exists." });
                }

                // Hash password using BCrypt
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);

                // Generate OTP Code (6-digits random number)
                var random = new Random();
                string otpCode = random.Next(100000, 999999).ToString();

                // Create User entity with default fields
                var user = new User
                {
                    Name = request.Name,
                    Username = request.Username,
                    Email = request.Email,
                    Password = hashedPassword,
                    Mobile = request.Mobile,
                    Address = request.Address,
                    PostCode = request.PostCode,
                    CreatedDate = DateTime.Now,
                    IsActive = true,
                    VerificationCode = otpCode,
                    CodeExpiredAt = DateTime.Now.AddMinutes(5),
                    IsVerified = false
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Map default role in user_roles
                try
                {
                    string roleName = request.Username.ToLower() == "admin" ? "Admin" : "Customer";
                    var targetRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == roleName);
                    if (targetRole != null)
                    {
                        _context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = targetRole.RoleId });
                        await _context.SaveChangesAsync();
                    }
                }
                catch (Exception roleEx)
                {
                    Console.WriteLine($"[Register Warning] Failed to assign user role: {roleEx.Message}");
                }

                // Send OTP Email asynchronously (fire-and-forget)
                string emailBody = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 500px; margin: 0 auto; border: 1px solid #eee; padding: 20px; border-radius: 8px;'>
                        <h2 style='color: #ff5722; text-align: center;'>Xác thực tài khoản FastFoodHub</h2>
                        <p>Chào <b>{user.Name ?? "bạn"}</b>,</p>
                        <p>Cảm ơn bạn đã đăng ký tài khoản tại FastFoodHub. Vui lòng sử dụng mã OTP dưới đây để hoàn tất xác thực tài khoản của bạn:</p>
                        <div style='text-align: center; margin: 30px 0;'>
                            <span style='font-size: 28px; font-weight: bold; letter-spacing: 5px; color: #ff5722; background-color: #fff3e0; padding: 10px 20px; border-radius: 5px; border: 1px dashed #ffb74d;'>{otpCode}</span>
                        </div>
                        <p style='color: red; font-size: 13px;'>* Mã OTP này có hiệu lực trong vòng <b>5 phút</b>.</p>
                        <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'/>
                        <p style='font-size: 12px; color: #999; text-align: center;'>Nếu bạn không thực hiện yêu cầu này, vui lòng bỏ qua email này.</p>
                    </div>";

                string toEmail = user.Email ?? string.Empty;
                string subject = "Mã xác thực tài khoản OTP - FastFoodHub";

                _ = Task.Run(async () =>
                {
                    await _emailService.SendEmailAsync(toEmail, subject, emailBody);
                });

                // In ra console để dễ dàng lấy mã OTP test khi chạy local (không cần mở mail)
                Console.WriteLine($"\n==================================================");
                Console.WriteLine($"[Register OTP Debug] User: {user.Username}, Email: {user.Email}");
                Console.WriteLine($"[Register OTP Debug] OTP Code: {otpCode}");
                Console.WriteLine($"==================================================\n");

                return Ok(new { message = "Đăng ký thành công, vui lòng kiểm tra email để nhập mã xác thực", userId = user.UserId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred during registration.", error = ex.Message });
            }
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == request.Email.ToLower());
                if (user == null)
                {
                    return BadRequest(new { message = "Email không tồn tại trên hệ thống." });
                }

                if (user.IsVerified == true)
                {
                    return BadRequest(new { message = "Tài khoản đã được xác thực trước đó." });
                }

                if (user.VerificationCode != request.OtpCode)
                {
                    return BadRequest(new { message = "Mã OTP không hợp lệ." });
                }

                if (user.CodeExpiredAt < DateTime.Now)
                {
                    return BadRequest(new { message = "Mã OTP đã hết hạn sử dụng." });
                }

                // Verify user
                user.IsVerified = true;
                user.VerificationCode = null;
                user.CodeExpiredAt = null;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Xác thực thành công, bạn có thể đăng nhập" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred during OTP verification.", error = ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDTO request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                // Find User by Username
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
                if (user == null)
                {
                    return BadRequest(new { message = "Invalid username or password." });
                }

                // Verify Password using BCrypt, fall back to plain text comparison if database hash is not a BCrypt hash
                bool isPasswordValid = false;
                if (user.Password != null)
                {
                    if (user.Password.StartsWith("$2a$") || user.Password.StartsWith("$2b$") || user.Password.StartsWith("$2y$"))
                    {
                        try
                        {
                            isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.Password);
                        }
                        catch
                        {
                            isPasswordValid = false;
                        }
                    }
                    else
                    {
                        // Fallback for legacy plain text passwords in database
                        isPasswordValid = (request.Password == user.Password);
                    }
                }

                if (!isPasswordValid)
                {
                    return BadRequest(new { message = "Invalid username or password." });
                }

                // Security check: Verify OTP status (Bypass for admin)
                if (user.Username?.ToLower() != "admin" && user.IsVerified != true)
                {
                    return Unauthorized(new { message = "Tài khoản chưa được xác thực" });
                }

                // Generate JWT Token
                string token = await GenerateJwtTokenAsync(user);

                return Ok(new { message = "Login successful.", token = token });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred during login.", error = ex.Message });
            }
        }

        private async Task<string> GenerateJwtTokenAsync(User user)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var keyStr = jwtSettings["Key"] ?? throw new InvalidOperationException("JWT Key is not configured.");
            var key = Encoding.UTF8.GetBytes(keyStr);

            // Retrieve roles from user_roles
            var roles = await _context.UserRoles
                .Where(ur => ur.UserId == user.UserId)
                .Select(ur => ur.Role.RoleName)
                .ToListAsync();

            // Fallback to default role based on username if no roles are mapped
            if (!roles.Any())
            {
                string legacyRole = user.Username?.ToLower() == "admin" ? "Admin" : "Customer";
                roles.Add(legacyRole);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Username ?? string.Empty)
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.Now.AddDays(7),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                Issuer = jwtSettings["Issuer"],
                Audience = jwtSettings["Audience"]
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
