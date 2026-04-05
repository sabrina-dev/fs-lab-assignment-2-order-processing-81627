using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public DbSet<ProductReadModel> Products => Set<ProductReadModel>();

    public DbSet<CustomerReadModel> Customers => Set<CustomerReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(order => order.Id);
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.Property(order => order.OrderNumber).HasMaxLength(64).IsRequired();
            entity.Property(order => order.CustomerName).HasMaxLength(256).IsRequired();
            entity.Property(order => order.CustomerEmail).HasMaxLength(256).IsRequired();
            entity.Property(order => order.PaymentMethodToken).HasMaxLength(128);
            entity.Property(order => order.CardLast4).HasMaxLength(8);
            entity.Property(order => order.Currency).HasMaxLength(8).IsRequired();
            entity.Property(order => order.FailureReason).HasMaxLength(1024);
            entity.Property(order => order.InventoryReservationId).HasMaxLength(64);
            entity.Property(order => order.PaymentReference).HasMaxLength(64);
            entity.Property(order => order.ShipmentReference).HasMaxLength(64);

            entity.OwnsOne(order => order.ShippingAddress, address =>
            {
                address.Property(value => value.Line1).HasMaxLength(256).IsRequired();
                address.Property(value => value.Line2).HasMaxLength(256);
                address.Property(value => value.City).HasMaxLength(128).IsRequired();
                address.Property(value => value.State).HasMaxLength(128).IsRequired();
                address.Property(value => value.PostalCode).HasMaxLength(32).IsRequired();
                address.Property(value => value.Country).HasMaxLength(8).IsRequired();
            });

            entity.HasMany(order => order.Items)
                .WithOne()
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(order => order.StatusHistory)
                .WithOne()
                .HasForeignKey(history => history.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ProductName).HasMaxLength(256).IsRequired();
        });

        modelBuilder.Entity<OrderStatusHistory>(entity =>
        {
            entity.HasKey(history => history.Id);
            entity.Property(history => history.FailureReason).HasMaxLength(1024);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Type).HasMaxLength(256).IsRequired();
            entity.Property(message => message.RoutingKey).HasMaxLength(256).IsRequired();
            entity.Property(message => message.Payload).IsRequired();
            entity.Property(message => message.Error).HasMaxLength(2048);
        });

        modelBuilder.Entity<InboxMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.HasIndex(message => message.EventId).IsUnique();
            entity.Property(message => message.EventType).HasMaxLength(256).IsRequired();
        });

        modelBuilder.Entity<ProductReadModel>(entity =>
        {
            entity.HasKey(product => product.Id);
            entity.Property(product => product.Sku).HasMaxLength(64).IsRequired();
            entity.Property(product => product.Name).HasMaxLength(256).IsRequired();
        });

        modelBuilder.Entity<CustomerReadModel>(entity =>
        {
            entity.HasKey(customer => customer.Id);
            entity.Property(customer => customer.Name).HasMaxLength(256).IsRequired();
            entity.Property(customer => customer.Email).HasMaxLength(256).IsRequired();
        });
    }
}
