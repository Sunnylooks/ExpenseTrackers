using Microsoft.EntityFrameworkCore;
using ExpenseTrackers.Models;

namespace ExpenseTrackers.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Users> Users { get; set; }
        public DbSet<Transactions> Transactions { get; set; }
        public DbSet<TransactionDetails> TransactionDetails { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Users entity
            modelBuilder.Entity<Users>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Password).IsRequired().HasMaxLength(256);
            });

            // Configure Transactions entity
            modelBuilder.Entity<Transactions>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Date).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
                entity.Property(e => e.GrandTotal).HasColumnType("decimal(18,2)").HasDefaultValue(0);

                // Relationship: One User has Many Transactions
                entity.HasOne(e => e.User)
                    .WithMany(u => u.Transactions)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure TransactionDetails entity
            modelBuilder.Entity<TransactionDetails>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ItemName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Nominal).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(e => e.Category).IsRequired().HasMaxLength(100);

                // Relationship: One Transaction has Many TransactionDetails
                entity.HasOne(e => e.Transaction)
                    .WithMany(t => t.TransactionDetails)
                    .HasForeignKey(e => e.TransactionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
