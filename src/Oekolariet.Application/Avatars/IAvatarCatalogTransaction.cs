namespace Oekolariet.Application.Avatars;

public interface IAvatarCatalogTransaction
{
    Task ExecuteAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken ct);
}
