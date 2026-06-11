namespace FastFoodHubAPI.Services
{
    public interface IAuditLogService
    {
        void LogAction(int? userId, string action, string tableName, int? recordId);
    }
}
