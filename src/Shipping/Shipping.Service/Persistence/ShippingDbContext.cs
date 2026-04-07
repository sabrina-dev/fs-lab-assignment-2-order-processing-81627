using Microsoft.EntityFrameworkCore;
using Shipping.Service.Domain;

namespace Shipping.Service.Persistence;

public sealed class ShippingDbContext(DbContextOptions<ShippingDbContext> options) : DbContext(options)
{
    public DbSet<ShipmentRecord> ShipmentRecords => Set<ShipmentRecord>();
    public DbSet<ShipmentItemRecord> ShipmentItemRecords => Set<ShipmentItemRecord>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShipmentRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.HasIndex(record => record.OrderId).IsUnique();
            entity.Property(record => record.OrderNumber).HasMaxLength(64).IsRequired();
            entity.Property(record => record.CorrelationId).HasMaxLength(128).IsRequired();
            entity.Property(record => record.PaymentReference).HasMaxLength(64).IsRequired();
            entity.Property(record => record.CustomerName).HasMaxLength(256).IsRequired();
            entity.Property(record => record.CarrierName).HasMaxLength(128).IsRequired();
            entity.Property(record => record.ShipmentReference).HasMaxLength(64).IsRequired();
            entity.Property(record => record.TrackingNumber).HasMaxLength(64).IsRequired();
            entity.Property(record => record.DestinationCountry).HasMaxLength(8).IsRequired();
            entity.Property(record => record.FailureReason).HasMaxLength(512);
            entity.HasMany(record => record.Items)
                .WithOne(item => item.ShipmentRecord)
                .HasForeignKey(item => item.ShipmentRecordId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ShipmentItemRecord>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ProductName).HasMaxLength(256).IsRequired();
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
