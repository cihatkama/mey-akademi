using MeyAkademi.Application.Interfaces.Repositories;
using MeyAkademi.Persistence.Contexts;

namespace MeyAkademi.Persistence.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);

    // DbContext'in yaşam döngüsünü DI container yönetir; burada ayrıca dispose edilmez.
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }
}
