using Microsoft.EntityFrameworkCore;
using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;

namespace Oekolariet.Infrastructure;

internal sealed class UnitOfWork(OekolarietDbContext db) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(ex);
        }
    }
}
