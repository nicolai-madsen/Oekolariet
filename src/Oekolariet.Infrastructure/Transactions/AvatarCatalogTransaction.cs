using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Oekolariet.Application.Avatars;
using Oekolariet.Application.Common.Errors;

namespace Oekolariet.Infrastructure.Transactions;

internal sealed class AvatarCatalogTransaction(OekolarietDbContext db)
    : IAvatarCatalogTransaction
{
    public async Task ExecuteAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken ct)
    {
        try
        {
            // Protect the complete catalog update from concurrent changes.
            await using var transaction =
                await db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, ct);

            await operation(ct);

            await transaction.CommitAsync(ct);
        }
        catch (SqlException ex) when (ex.Number == 1205)
        {
            throw new ConflictException(
                "Kataloget er ændret. Genindlæs kataloget og prøv igen.");
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 1205 })
        {
            throw new ConflictException(
                "Kataloget er ændret. Genindlæs kataloget og prøv igen.");
        }
    }
}
