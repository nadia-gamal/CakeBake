using System.Data.Common;
using CakeBake.Enums;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CakeBake.Tests.TestSupport;

public sealed class ConcurrentOrderStatusInterceptor(int orderId) : DbCommandInterceptor
{
    public bool WasApplied { get; private set; }

    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (!WasApplied && command.CommandText.Contains("UPDATE \"Orders\"", StringComparison.OrdinalIgnoreCase))
        {
            await using var concurrentUpdate = command.Connection!.CreateCommand();
            concurrentUpdate.Transaction = command.Transaction;
            concurrentUpdate.CommandText = "UPDATE \"Orders\" SET \"Status\" = @status WHERE \"Id\" = @id";
            AddParameter(concurrentUpdate, "@status", (int)OrderStatus.Preparing);
            AddParameter(concurrentUpdate, "@id", orderId);
            await concurrentUpdate.ExecuteNonQueryAsync(cancellationToken);
            WasApplied = true;
        }

        return result;
    }

    private static void AddParameter(DbCommand command, string name, int value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
