using System.Text;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.Services;
using FastFoodHubAPI.Middlewares;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// 1. Add services to the container
builder.Services.AddControllers();
builder.Services.AddSingleton<IAuditLogService, AuditLogService>();
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddTransient<IEmailService, EmailService>();

// 2. Configure DbContext with MySQL Pomelo
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<FastfooddbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.Parse("9.5.0-mysql")));

// 3. Configure JWT Bearer Authentication
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is not configured in appsettings.json.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

// 4. Configure Swagger with Security Definition (Bearer token)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "FastFoodHub API",
        Version = "v1",
        Description = "API for FastFoodHub system with JWT Authentication"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer' followed by a space and then your token.\nExample: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

// 5. Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Learn more about configuring OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Seed Admin Account
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<FastfooddbContext>();

        // Auto-patch Database Schema if columns/tables are missing
        try
        {
            var conn = context.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
            {
                await conn.OpenAsync();
            }
            using (var cmd = conn.CreateCommand())
            {
                // 1. Check & Create coupons table
                cmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'fastfooddb' AND TABLE_NAME = 'coupons'";
                var hasCoupons = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasCoupons)
                {
                    cmd.CommandText = @"
                        CREATE TABLE coupons (
                            CouponId INT AUTO_INCREMENT PRIMARY KEY,
                            Code VARCHAR(50) NOT NULL,
                            DiscountPercent DECIMAL(5,2) NULL,
                            ExpiryDate DATETIME NOT NULL,
                            IsActive TINYINT(1) NOT NULL DEFAULT 1,
                            UNIQUE KEY UQ_coupons_Code (Code)
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Created coupons table.");
                }

                // 2. Check & Create reviews table
                cmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'fastfooddb' AND TABLE_NAME = 'reviews'";
                var hasReviews = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasReviews)
                {
                    cmd.CommandText = @"
                        CREATE TABLE reviews (
                            Id INT AUTO_INCREMENT PRIMARY KEY,
                            ProductId INT NOT NULL,
                            UserId INT NOT NULL,
                            Rating INT NOT NULL,
                            Comment TEXT NULL,
                            CreatedDate DATETIME NULL,
                            CONSTRAINT fk_reviews_products FOREIGN KEY (ProductId) REFERENCES products(ProductId) ON DELETE CASCADE,
                            CONSTRAINT fk_reviews_users FOREIGN KEY (UserId) REFERENCES users(UserId) ON DELETE CASCADE
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Created reviews table.");
                }

                // 3. Check & Create audit_logs table
                cmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'fastfooddb' AND TABLE_NAME = 'audit_logs'";
                var hasAuditLogs = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasAuditLogs)
                {
                    cmd.CommandText = @"
                        CREATE TABLE audit_logs (
                            Id INT AUTO_INCREMENT PRIMARY KEY,
                            UserId INT NULL,
                            Action VARCHAR(100) NOT NULL,
                            TableName VARCHAR(100) NOT NULL,
                            RecordId INT NULL,
                            Timestamp DATETIME NOT NULL,
                            CONSTRAINT fk_audit_logs_users FOREIGN KEY (UserId) REFERENCES users(UserId) ON DELETE SET NULL
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Created audit_logs table.");
                }

                // 4. Check & Add verification/verification status columns to users table
                cmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'fastfooddb' AND TABLE_NAME = 'users' AND COLUMN_NAME = 'IsVerified'";
                var hasIsVerified = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasIsVerified)
                {
                    cmd.CommandText = "ALTER TABLE users ADD COLUMN IsVerified TINYINT(1) NULL DEFAULT 0, ADD COLUMN VerificationCode VARCHAR(6) NULL, ADD COLUMN CodeExpiredAt DATETIME NULL;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Added verification columns to users table.");
                }

                // 5. Check & Add CouponId to carts table
                cmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'fastfooddb' AND TABLE_NAME = 'carts' AND COLUMN_NAME = 'CouponId'";
                var hasCartCouponId = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasCartCouponId)
                {
                    cmd.CommandText = "ALTER TABLE carts ADD COLUMN CouponId INT NULL, ADD CONSTRAINT fk_carts_coupons FOREIGN KEY (CouponId) REFERENCES coupons(CouponId) ON DELETE SET NULL;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Added CouponId column to carts table.");
                }

                // 6. Check & Add CouponId to orders table
                cmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'fastfooddb' AND TABLE_NAME = 'orders' AND COLUMN_NAME = 'CouponId'";
                var hasOrderCouponId = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasOrderCouponId)
                {
                    cmd.CommandText = "ALTER TABLE orders ADD COLUMN CouponId INT NULL, ADD CONSTRAINT fk_orders_coupons FOREIGN KEY (CouponId) REFERENCES coupons(CouponId) ON DELETE SET NULL;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Added CouponId column to orders table.");
                }
            }
        }
        catch (Exception dbEx)
        {
            Console.WriteLine($"[DB Patch Warning] Failed to patch database schema: {dbEx.Message}");
        }

        var adminUser = await context.Users.FirstOrDefaultAsync(u => u.Username == "admin");
        if (adminUser == null)
        {
            var emailExists = await context.Users.AnyAsync(u => u.Email == "admin@fastfoodhub.com");
            var mobileExists = await context.Users.AnyAsync(u => u.Mobile == "0900000000");

            var newAdmin = new User
            {
                Name = "Administrator",
                Username = "admin",
                Email = emailExists ? $"admin_{Guid.NewGuid().ToString().Substring(0, 5)}@fastfoodhub.com" : "admin@fastfoodhub.com",
                Password = BCrypt.Net.BCrypt.HashPassword("123456"),
                Mobile = mobileExists ? $"09{new Random().Next(10000000, 99999999)}" : "0900000000",
                Address = "System Admin",
                PostCode = "000000",
                CreatedDate = DateTime.Now,
                Role = "Admin",
                IsVerified = true
            };
            context.Users.Add(newAdmin);
            await context.SaveChangesAsync();
            Console.WriteLine("[Seeding] Admin user 'admin' with password '123456' seeded successfully.");
        }
        else
        {
            // Ensure the admin user's role is Admin and password is set to BCrypt of '123456' if it was changed
            bool updated = false;
            if (adminUser.Role != "Admin")
            {
                adminUser.Role = "Admin";
                updated = true;
            }
            if (adminUser.IsVerified != true)
            {
                adminUser.IsVerified = true;
                updated = true;
            }
            if (updated)
            {
                await context.SaveChangesAsync();
                Console.WriteLine("[Seeding] Admin user properties updated (Role: Admin, IsVerified: True).");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Seeding Error] Failed to seed Admin user: {ex.Message}");
    }
}

app.UseMiddleware<ExceptionMiddleware>();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "FastFoodHub API v1");
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseDefaultFiles();
app.UseStaticFiles();

// CORS middleware must be placed before Authentication and Authorization
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
