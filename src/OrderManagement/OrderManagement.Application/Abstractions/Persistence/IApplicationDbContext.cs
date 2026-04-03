using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Abstractions.Persistence;

public interface IApplicationDbContext
{
    DbSet<Order> Orders { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    DbSet<InboxMessage> InboxMessages { get; }

    DbSet<ProductReadModel> Products { get; }

    DbSet<CustomerReadModel> Customers { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
