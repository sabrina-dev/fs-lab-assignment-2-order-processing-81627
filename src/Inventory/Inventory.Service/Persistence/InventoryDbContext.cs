using Inventory.Service.Domain;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Service.Persistence;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<InventoryRecord> InventoryRecords => Set<InventoryRecord>();
    public DbSet<InventoryReservation> InventoryReservations => Set<InventoryReservation>();
    public DbSet<InventoryReservationItem> InventoryReservationItems => Set<InventoryReservationItem>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.Property(record => record.Sku).HasMaxLength(64).IsRequired();
            entity.Property(record => record.ProductName).HasMaxLength(256).IsRequired();
        });

        modelBuilder.Entity<InventoryReservation>(entity =>
        {
            entity.HasKey(reservation => reservation.Id);
            entity.HasIndex(reservation => reservation.OrderId).IsUnique();
            entity.Property(reservation => reservation.OrderNumber).HasMaxLength(64).IsRequired();
            entity.Property(reservation => reservation.CorrelationId).HasMaxLength(128).IsRequired();
            entity.Property(reservation => reservation.ReservationReference).HasMaxLength(64);
            entity.Property(reservation => reservation.FailureReason).HasMaxLength(512);
            entity.HasMany(reservation => reservation.Items)
                .WithOne(item => item.Reservation)
                .HasForeignKey(item => item.ReservationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InventoryReservationItem>(entity =>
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
