using Dashboard.Models;
using Microsoft.EntityFrameworkCore;


namespace Dashboard.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Unit> Units { get; set; }
        public DbSet<Dispenser> Dispensers { get; set; }
        public DbSet<DispenserLog> DispenserLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Unit>()
                .ToTable("tbCoStation", "Build_File") // table name + schema
                .HasKey(u => u.UnitID); // adjust key property name

            modelBuilder.Entity<Dispenser>()
                .HasKey(d => d.DispenserID);

            modelBuilder.Entity<Dispenser>()
                .Property(d => d.DispenserID)
                .ValueGeneratedNever();

            modelBuilder.Entity<Dispenser>()
                .ToTable(tb =>
                {
                    tb.HasTrigger("trg_CheckUnitID");
                });
        }

    }
}
