using Microsoft.EntityFrameworkCore;
using tsa.Domains;

namespace tsa.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<JobListing> JobListings => Set<JobListing>();

    public DbSet<AlertDelivery> AlertDeliveries => Set<AlertDelivery>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<JobListing>(entity =>
        {
            entity.ToTable("JobListings");
            entity.HasKey(j => j.Id);

            entity.Property(j => j.ExternalId).IsRequired();
            entity.HasIndex(j => j.ExternalId).IsUnique();
            
        });
    }
}
