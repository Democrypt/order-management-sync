using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Order> Orders { get; }
    DbSet<ExternalDocument> ExternalDocuments { get; }
    DbSet<SyncLog> SyncLogs { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
