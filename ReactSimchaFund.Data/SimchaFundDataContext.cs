using Microsoft.EntityFrameworkCore;

namespace ReactSimchaFund.Data;

public class SimchaFundDataContext : DbContext
{
    private readonly string _connectionString;

    public SimchaFundDataContext(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer(_connectionString);
    }

    public DbSet<Contributor> Contributors { get; set; }
    public DbSet<Simcha> Simchas { get; set; }
    public DbSet<Deposit> Deposits { get; set; }
    public DbSet<SimchaContribution> SimchaContributions { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Contributor>()
            .Property(c => c.Name)
            .HasMaxLength(100)
            .IsRequired();

        modelBuilder.Entity<Contributor>()
            .Property(c => c.PhoneNumber)
            .HasMaxLength(30);

        modelBuilder.Entity<Contributor>()
            .Property(c => c.Notes)
            .HasMaxLength(500);

        modelBuilder.Entity<Simcha>()
            .Property(s => s.Name)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<Simcha>()
            .Property(s => s.GiftDescription)
            .HasMaxLength(300);

        modelBuilder.Entity<Deposit>()
            .Property(d => d.Amount)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<Deposit>()
            .Property(d => d.Description)
            .HasMaxLength(300)
            .IsRequired();

        modelBuilder.Entity<Simcha>()
            .Property(s => s.TotalGiftCost)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SimchaContribution>()
            .Property(c => c.Amount)
            .HasColumnType("decimal(18,2)");

        foreach (var relationship in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            relationship.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
