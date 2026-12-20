using Microsoft.EntityFrameworkCore;
using TeatroStorchi.Api.Models;

namespace TeatroStorchi.Api.Data;

public sealed class TheaterDbContext(DbContextOptions<TheaterDbContext> options)
    : DbContext(options)
{
    public DbSet<TheaterEvent> TheaterEvents => Set<TheaterEvent>();
    public DbSet<TheaterPerformance> TheaterPerformances => Set<TheaterPerformance>();
    public DbSet<TheaterVisitor> TheaterVisitors => Set<TheaterVisitor>();
    public DbSet<TheaterReservation> TheaterReservations => Set<TheaterReservation>();
    public DbSet<TheaterFeedback> TheaterFeedback => Set<TheaterFeedback>();
    public DbSet<TheaterUser> TheaterUsers => Set<TheaterUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TheaterEvent>()
            .HasIndex(item => new { item.Title, item.Category });

        modelBuilder.Entity<TheaterPerformance>()
            .HasIndex(item => item.StartsAtUtc);
        modelBuilder.Entity<TheaterPerformance>()
            .Property(item => item.TicketPrice)
            .HasPrecision(10, 2);
        modelBuilder.Entity<TheaterPerformance>()
            .HasOne(item => item.TheaterEvent)
            .WithMany(item => item.Performances)
            .HasForeignKey(item => item.TheaterEventId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TheaterVisitor>()
            .HasIndex(item => item.Email)
            .IsUnique();

        modelBuilder.Entity<TheaterUser>()
            .HasIndex(item => item.Email)
            .IsUnique();

        modelBuilder.Entity<TheaterReservation>()
            .HasIndex(item => item.ConfirmationCode)
            .IsUnique();
        modelBuilder.Entity<TheaterReservation>()
            .HasOne(item => item.TheaterPerformance)
            .WithMany(item => item.Reservations)
            .HasForeignKey(item => item.TheaterPerformanceId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TheaterReservation>()
            .HasOne(item => item.TheaterVisitor)
            .WithMany(item => item.Reservations)
            .HasForeignKey(item => item.TheaterVisitorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TheaterFeedback>()
            .HasIndex(item => new { item.TheaterPerformanceId, item.TheaterVisitorId })
            .IsUnique();
        modelBuilder.Entity<TheaterFeedback>()
            .HasOne(item => item.TheaterPerformance)
            .WithMany(item => item.Feedback)
            .HasForeignKey(item => item.TheaterPerformanceId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TheaterFeedback>()
            .HasOne(item => item.TheaterVisitor)
            .WithMany(item => item.Feedback)
            .HasForeignKey(item => item.TheaterVisitorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
