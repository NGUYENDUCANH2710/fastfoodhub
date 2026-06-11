using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using FastFoodHubAPI.Models;

namespace FastFoodHubAPI.Services
{
    public class AuditLogService : IAuditLogService
    {
        private readonly IServiceProvider _serviceProvider;

        public AuditLogService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public void LogAction(int? userId, string action, string tableName, int? recordId)
        {
            // Run the database write in a separate thread so it doesn't block the main HTTP request flow
            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<FastfooddbContext>();

                    var log = new AuditLog
                    {
                        UserId = userId,
                        Action = action,
                        TableName = tableName,
                        RecordId = recordId,
                        Timestamp = DateTime.Now
                    };

                    context.AuditLogs.Add(log);
                    await context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    // Log to console/diagnostics
                    Console.WriteLine($"[AuditLog Error] Failed to write log: {ex.Message}");
                }
            });
        }
    }
}
