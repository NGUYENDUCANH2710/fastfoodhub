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
builder.Services.AddMemoryCache();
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
            var dbName = !string.IsNullOrEmpty(conn.Database) ? conn.Database : "fastfooddb";
            using (var cmd = conn.CreateCommand())
            {
                // 1. Check & Create coupons table
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'coupons'";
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
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'reviews'";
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
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'audit_logs'";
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
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'users' AND COLUMN_NAME = 'IsVerified'";
                var hasIsVerified = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasIsVerified)
                {
                    cmd.CommandText = "ALTER TABLE users ADD COLUMN IsVerified TINYINT(1) NULL DEFAULT 0, ADD COLUMN VerificationCode VARCHAR(6) NULL, ADD COLUMN CodeExpiredAt DATETIME NULL;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Added verification columns to users table.");
                }

                // 5. Check & Add CouponId to carts table
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'carts' AND COLUMN_NAME = 'CouponId'";
                var hasCartCouponId = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasCartCouponId)
                {
                    cmd.CommandText = "ALTER TABLE carts ADD COLUMN CouponId INT NULL, ADD CONSTRAINT fk_carts_coupons FOREIGN KEY (CouponId) REFERENCES coupons(CouponId) ON DELETE SET NULL;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Added CouponId column to carts table.");
                }

                // 6. Check & Drop old flat orders table if it has ProductId column
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'orders' AND COLUMN_NAME = 'ProductId'";
                var isOldOrdersTable = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (isOldOrdersTable)
                {
                    cmd.CommandText = "DROP TABLE IF EXISTS orders;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Dropped old flat orders table to prepare for master-detail structure.");
                }

                // 7. Check & Create new orders table (Master)
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'orders'";
                var hasNewOrdersTable = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasNewOrdersTable)
                {
                    cmd.CommandText = @"
                        CREATE TABLE orders (
                            OrderId INT AUTO_INCREMENT PRIMARY KEY,
                            OrderNo VARCHAR(100) NOT NULL,
                            UserId INT NULL,
                            OrderDate DATETIME NULL,
                            TotalAmount DECIMAL(10,2) NOT NULL,
                            Status VARCHAR(50) NULL,
                            PaymentId INT NULL,
                            CouponId INT NULL,
                            UNIQUE KEY UQ_orders_OrderNo (OrderNo),
                            CONSTRAINT fk_orders_users FOREIGN KEY (UserId) REFERENCES users(UserId) ON DELETE SET NULL,
                            CONSTRAINT fk_orders_payment FOREIGN KEY (PaymentId) REFERENCES payment(PaymentId) ON DELETE SET NULL,
                            CONSTRAINT fk_orders_coupons FOREIGN KEY (CouponId) REFERENCES coupons(CouponId) ON DELETE SET NULL
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Created new normalized orders table.");
                }

                // 8. Check & Create order_details table (Detail)
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'order_details'";
                var hasOrderDetailsTable = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasOrderDetailsTable)
                {
                    cmd.CommandText = @"
                        CREATE TABLE order_details (
                            OrderDetailId INT AUTO_INCREMENT PRIMARY KEY,
                            OrderId INT NOT NULL,
                            ProductId INT NOT NULL,
                            Quantity INT NOT NULL,
                            UnitPrice DECIMAL(10,2) NOT NULL,
                            CONSTRAINT fk_order_details_orders FOREIGN KEY (OrderId) REFERENCES orders(OrderId) ON DELETE CASCADE,
                            CONSTRAINT fk_order_details_products FOREIGN KEY (ProductId) REFERENCES products(ProductId) ON DELETE RESTRICT
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Created order_details table.");
                }

                // 9. Drop CardNo and other PCI-DSS violation fields from payment table, and add transaction columns
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'payment' AND COLUMN_NAME = 'CardNo'";
                var hasCardNo = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (hasCardNo)
                {
                    cmd.CommandText = @"
                        ALTER TABLE payment 
                        DROP COLUMN CardNo, 
                        DROP COLUMN ExpiryDate, 
                        DROP COLUMN CvvNo, 
                        DROP COLUMN Name, 
                        DROP COLUMN Address,
                        ADD COLUMN TransactionId VARCHAR(100) NULL,
                        ADD COLUMN PaymentStatus VARCHAR(50) NULL,
                        ADD COLUMN PaymentDate DATETIME NULL;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Restructured payment table to be PCI-DSS compliant.");
                }

                // 10. Drop Role column from users if it still exists, and add IsActive if missing
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'users' AND COLUMN_NAME = 'Role'";
                var hasRoleColumn = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (hasRoleColumn)
                {
                    cmd.CommandText = "ALTER TABLE users DROP COLUMN Role;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Dropped legacy Role column from users table.");
                }

                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'users' AND COLUMN_NAME = 'IsActive'";
                var hasIsActive = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasIsActive)
                {
                    cmd.CommandText = "ALTER TABLE users ADD COLUMN IsActive TINYINT(1) NULL DEFAULT 1;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Added IsActive column to users table.");
                }

                // 11. Check & Create roles table
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'roles'";
                var hasRoles = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasRoles)
                {
                    cmd.CommandText = @"
                        CREATE TABLE roles (
                            RoleId INT AUTO_INCREMENT PRIMARY KEY,
                            RoleName VARCHAR(50) NOT NULL,
                            UNIQUE KEY UQ_roles_Name (RoleName)
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Created roles table.");
                }

                // 12. Check & Create user_roles table
                cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{dbName}' AND TABLE_NAME = 'user_roles'";
                var hasUserRoles = Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
                if (!hasUserRoles)
                {
                    cmd.CommandText = @"
                        CREATE TABLE user_roles (
                            UserRoleId INT AUTO_INCREMENT PRIMARY KEY,
                            UserId INT NOT NULL,
                            RoleId INT NOT NULL,
                            UNIQUE KEY UQ_user_roles_User_Role (UserId, RoleId),
                            CONSTRAINT fk_user_roles_users FOREIGN KEY (UserId) REFERENCES users(UserId) ON DELETE CASCADE,
                            CONSTRAINT fk_user_roles_roles FOREIGN KEY (RoleId) REFERENCES roles(RoleId) ON DELETE CASCADE
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Created user_roles table.");
                }

                // 13. Seed default roles into roles table
                cmd.CommandText = "SELECT COUNT(*) FROM roles WHERE RoleName IN ('Admin', 'Customer')";
                var rolesSeededCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                if (rolesSeededCount < 2)
                {
                    cmd.CommandText = @"
                        INSERT IGNORE INTO roles (RoleName) VALUES ('Admin'), ('Customer');";
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[DB Patch] Seeded default roles 'Admin' and 'Customer'.");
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
                IsVerified = true,
                IsActive = true
            };
            context.Users.Add(newAdmin);
            await context.SaveChangesAsync();
            Console.WriteLine("[Seeding] Admin user 'admin' with password '123456' seeded successfully.");
 
            // Map admin role to admin user in user_roles
            var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.RoleName == "Admin");
            if (adminRole != null)
            {
                context.UserRoles.Add(new UserRole { UserId = newAdmin.UserId, RoleId = adminRole.RoleId });
                await context.SaveChangesAsync();
                Console.WriteLine("[Seeding] Admin role mapped to new Admin user in user_roles.");
            }
        }
        else
        {
            // Ensure the admin user's properties are correct
            bool updated = false;
            if (adminUser.IsVerified != true)
            {
                adminUser.IsVerified = true;
                updated = true;
            }
            if (adminUser.IsActive != true)
            {
                adminUser.IsActive = true;
                updated = true;
            }
            if (updated)
            {
                await context.SaveChangesAsync();
                Console.WriteLine("[Seeding] Admin user properties updated (IsVerified: True, IsActive: True).");
            }
 
            // Map admin role to admin user in user_roles if not already mapped
            var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.RoleName == "Admin");
            if (adminRole != null)
            {
                var userRoleExists = await context.UserRoles.AnyAsync(ur => ur.UserId == adminUser.UserId && ur.RoleId == adminRole.RoleId);
                if (!userRoleExists)
                {
                    context.UserRoles.Add(new UserRole { UserId = adminUser.UserId, RoleId = adminRole.RoleId });
                    await context.SaveChangesAsync();
                    Console.WriteLine("[Seeding] Admin role mapped to existing Admin user in user_roles.");
                }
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
