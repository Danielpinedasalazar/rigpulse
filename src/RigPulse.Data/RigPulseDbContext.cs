using Microsoft.EntityFrameworkCore;    // EF core, the translator
using RigPulse.Core.Models;             // your classes: Equipment, Run ...

namespace RigPulse.Data;

// DbContext = "the connection to the database". Yours is built on top of EF's
// "options" says which database to use; we hand it to the parent with base (options)
public class RigPulseDbContext(DbContextOptions<RigPulseDbContext> options) : DbContext(options)
{
    // DbSet = one table.
    // Set<Reading>() = "when someone asks for it, ask EF for that table"
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<Run> Runs => Set<Run>();
    public DbSet<Reading> Readings => Set<Reading>();
    public DbSet<Alert> Alerts => Set<Alert>();

    // OnModelCreating: EF calls this once, to ask for exra rules about the table
    // protected: only this class and its children can use it
    // ModelBuilder: is a tool for giving EF rules
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Reading>(reading =>     // rules for the readings table
        {
            // every reading must belong to a run that exists
            reading.HasOne<Run>()               // a reading has one run
                .WithMany()                     // a run has many readings
                .HasForeignKey(r => r.RunId);   // RunId is the link

            reading.HasIndex(r => new { r.RunId, r.Timestamp });
        });
        
        modelBuilder.Entity<Alert>(alert =>          // rules for the alerts table
        {
            alert.HasOne<Run>().WithMany().HasForeignKey(a => a.RunId);
            alert.HasOne<Reading>().WithMany().HasForeignKey(a => a.ReadingId);

            // Unique = no repeats: one alert per reading per sensor
            alert.HasIndex(a => new { a.ReadingId, a.Metric }).IsUnique();
        });
        
        // HasData means "these rows must exist in the table from the start"
        modelBuilder.Entity<Equipment>().HasData(
            new Equipment { Id = 1, Name = "Rig Alpha", Type = "Top drive" },
            new Equipment { Id = 2, Name = "Rig Bravo", Type = "Mud pump" },
            new Equipment { Id = 3, Name = "Rig Charlie", Type = "Draw works" });
    }
}