using CinemaAggregator.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaAggregator.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<VerificationCode> VerificationCodes => Set<VerificationCode>();
    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<UserSubscription> UserSubscriptions => Set<UserSubscription>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Content> Contents => Set<Content>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<ContentGenre> ContentGenres => Set<ContentGenre>();
    public DbSet<Person> Persons => Set<Person>();
    public DbSet<ContentPerson> ContentPersons => Set<ContentPerson>();
    public DbSet<Platform> Platforms => Set<Platform>();
    public DbSet<ContentAvailability> ContentAvailability => Set<ContentAvailability>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.Phone).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();


        modelBuilder.Entity<Payment>().HasIndex(p => p.TransactionId).IsUnique();

        modelBuilder.Entity<ContentGenre>().HasKey(cg => new { cg.ContentId, cg.GenreId });
        modelBuilder.Entity<ContentPerson>().HasKey(cp => new { cp.ContentId, cp.PersonId });

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.Subscription).WithMany(s => s.Payments)
            .HasForeignKey(p => p.SubscriptionId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserSession>()
            .HasOne(s => s.User).WithMany(u => u.Sessions)
            .HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<VerificationCode>()
            .HasOne(c => c.User).WithMany(u => u.VerificationCodes)
            .HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}