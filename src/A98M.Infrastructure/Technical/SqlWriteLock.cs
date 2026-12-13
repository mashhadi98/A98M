using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace A98M.Infrastructure.Technical;

internal static class SqlWriteLock
{
    public static async Task<IDbContextTransaction> AcquireAsync(DbContext db, string resource, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = """
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = @resourceName,
                    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
                SELECT @result;
                """;
            var parameter = command.CreateParameter();
            parameter.ParameterName = "@resourceName";
            parameter.Value = resource;
            command.Parameters.Add(parameter);
            if (await command.ExecuteScalarAsync(ct) is not int code || code < 0)
                throw new InvalidOperationException("The module write lock could not be acquired.");
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
