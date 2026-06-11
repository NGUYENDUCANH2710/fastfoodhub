using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;
using FastFoodHubAPI.Controllers;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs;
using FastFoodHubAPI.Services;

namespace FastFoodHubAPI.Tests
{
    public class AuthControllerTests : IDisposable
    {
        private readonly FastfooddbContext _context;
        private readonly IConfiguration _configuration;
        private readonly Mock<IEmailService> _emailServiceMock;

        public AuthControllerTests()
        {
            // Set up EF Core InMemory Database
            var options = new DbContextOptionsBuilder<FastfooddbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new FastfooddbContext(options);

            // Set up Configuration
            var inMemorySettings = new Dictionary<string, string>
            {
                {"Jwt:Key", "SuperSecretKeyForFastFoodHubAPIProject2026"},
                {"Jwt:Issuer", "FastFoodHubAPI"},
                {"Jwt:Audience", "FastFoodHubClients"}
            };

            _configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings)
                .Build();

            // Set up Email Service Mock
            _emailServiceMock = new Mock<IEmailService>();
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        [Fact]
        public async Task Register_ShouldCreateUserAndSendOtp_WhenDataIsValid()
        {
            // Arrange
            var controller = new AuthController(_context, _configuration, _emailServiceMock.Object);
            var registerRequest = new RegisterRequestDTO
            {
                Name = "Test User",
                Username = "testuser",
                Email = "test@example.com",
                Password = "password123",
                Mobile = "0123456789",
                Address = "Test Address",
                PostCode = "123456"
            };

            // Act
            var result = await controller.Register(registerRequest);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            dynamic data = okResult.Value;
            Assert.NotNull(data);
            
            // Verify user was added to DB
            var dbUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == "testuser");
            Assert.NotNull(dbUser);
            Assert.False(dbUser.IsVerified);
            Assert.NotNull(dbUser.VerificationCode);

            // Verify email service mock was called (via fire-and-forget task)
            await Task.Delay(100); // Wait briefly for fire-and-forget task to run
            _emailServiceMock.Verify(
                x => x.SendEmailAsync(
                    It.Is<string>(e => e == "test@example.com"),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
                Times.Once
            );
        }

        [Fact]
        public async Task VerifyOtp_ShouldVerifyUser_WhenOtpIsValidAndNotExpired()
        {
            // Arrange
            var controller = new AuthController(_context, _configuration, _emailServiceMock.Object);
            
            // Seed a user with unverified OTP
            var user = new User
            {
                Name = "Unverified User",
                Username = "unverified",
                Email = "unverified@example.com",
                Password = BCrypt.Net.BCrypt.HashPassword("password123"),
                VerificationCode = "123456",
                CodeExpiredAt = DateTime.Now.AddMinutes(5),
                IsVerified = false
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var verifyRequest = new VerifyOtpRequestDto
            {
                Email = "unverified@example.com",
                OtpCode = "123456"
            };

            // Act
            var result = await controller.VerifyOtp(verifyRequest);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var dbUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == "unverified@example.com");
            Assert.NotNull(dbUser);
            Assert.True(dbUser.IsVerified);
            Assert.Null(dbUser.VerificationCode);
        }

        [Fact]
        public async Task Login_ShouldReturnUnauthorized_WhenUserIsNotVerified()
        {
            // Arrange
            var controller = new AuthController(_context, _configuration, _emailServiceMock.Object);

            // Seed an unverified user
            var user = new User
            {
                Name = "Unverified User",
                Username = "unverified",
                Email = "unverified@example.com",
                Password = BCrypt.Net.BCrypt.HashPassword("password123"),
                IsVerified = false
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var loginRequest = new LoginRequestDTO
            {
                Username = "unverified",
                Password = "password123"
            };

            // Act
            var result = await controller.Login(loginRequest);

            // Assert
            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            dynamic data = unauthorizedResult.Value;
            Assert.NotNull(data);
        }
    }
}
