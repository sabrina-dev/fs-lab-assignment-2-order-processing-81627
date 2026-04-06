using Microsoft.EntityFrameworkCore;
using Payment.Service.Domain;

namespace Payment.Service.Persistence;

public sealed class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options)
{
    public DbSet<PaymentRecord> PaymentRecords => Set<PaymentRecord>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PaymentRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.HasIndex(record => record.OrderId).IsUnique();
            entity.Property(record => record.OrderNumber).HasMaxLength(64).IsRequired();
            entity.Property(record => record.CorrelationId).HasMaxLength(128).IsRequired();
            entity.Property(record => record.ReservationId).HasMaxLength(64).IsRequired();
            entity.Property(record => record.CustomerName).HasMaxLength(256).IsRequired();
            entity.Property(record => record.CustomerEmail).HasMaxLength(256).IsRequired();
            entity.Property(record => record.Currency).HasMaxLength(8).IsRequired();
            entity.Property(record => record.PaymentMethodToken).HasMaxLength(128);
            entity.Property(record => record.CardLast4).HasMaxLength(8);
            entity.Property(record => record.ShippingAddressLine1).HasMaxLength(256).IsRequired();
            entity.Property(record => record.ShippingAddressLine2).HasMaxLength(256);
            entity.Property(record => record.ShippingCity).HasMaxLength(128).IsRequired();
            entity.Property(record => record.ShippingState).HasMaxLength(128).IsRequired();
            entity.Property(record => record.ShippingPostalCode).HasMaxLength(32).IsRequired();
            entity.Property(record => record.ShippingCountry).HasMaxLength(8).IsRequired();
            entity.Property(record => record.PaymentReference).HasMaxLength(64).IsRequired();
            entity.Property(record => record.FailureReason).HasMaxLength(512);
        });

        modelBuilder.Entity<ProcessedMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.HasIndex(message => message.EventId).IsUnique();
            entity.Property(message => message.EventType).HasMaxLength(256).IsRequired();
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Type).HasMaxLength(256).IsRequired();
            entity.Property(message => message.RoutingKey).HasMaxLength(256).IsRequired();
            entity.Property(message => message.Payload).IsRequired();
            entity.Property(message => message.Error).HasMaxLength(2048);
        });
    }
}
