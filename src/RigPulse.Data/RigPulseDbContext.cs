using Microsoft.EntityFrameworkCore;   // EF Core queries and database mapping methods.
using RigPulse.Core.Models;            // Entity classes and alert severity codes.

namespace RigPulse.Data;

// The API and analyzer share this EF Core mapping.
// Each context tracks its own objects and pending writes.
// The constructor forwards the configured provider and connection options to DbContext.
public class RigPulseDbContext(DbContextOptions<RigPulseDbContext> options) : DbContext(options)
{
    // ------------------------------------------------------------
    // STEP 1: Expose the four query sources.
    // ------------------------------------------------------------

    // Each DbSet is a query starting point for one entity type.
    // The expression-bodied getters call Set<T>() without loading any rows.
    // For example, db.Readings.Where(...) builds a query.
    public DbSet<Equipment> Equipments => Set<Equipment>();   // Machine inventory.
    public DbSet<Run> Runs => Set<Run>();                     // Monitoring sessions.
    public DbSet<Reading> Readings => Set<Reading>();         // Individual measurement rows.
    public DbSet<Alert> Alerts => Set<Alert>();               // Anomalies detected by the analyzer.

    // EF calls this override to build the model.
    // Run.Equipment and Run.EquipmentId follow naming conventions, so EF discovers that
    // relationship without an explicit block.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ------------------------------------------------------------
        // STEP 2: Link readings to their parent run.
        // ------------------------------------------------------------

        // The lambda receives a mapping builder.
        // HasOne and WithMany describe one parent Run with many children.
        // HasForeignKey selects the child's Guid property that references Run.Id.
        modelBuilder.Entity<Reading>(reading =>
        {
            reading.HasOne<Run>()               // One Reading references one Run.
                .WithMany()                     // A Run can own many readings.
                .HasForeignKey(r => r.RunId);   // r is a Reading. Its RunId references Run.Id.

            // The column order supports filtering by RunId and scanning a time range within it.
            // This index permits equal timestamps.
            reading.HasIndex(r => new { r.RunId, r.Timestamp });
        });

        // ------------------------------------------------------------
        // STEP 3: Link each alert to a run and an exact reading.
        // ------------------------------------------------------------

        // Two separate foreign keys require an existing run and reading.
        // The analyzer is responsible for choosing a reading that actually belongs to that run.
        modelBuilder.Entity<Alert>(alert =>
        {
            alert.HasOne<Run>().WithMany().HasForeignKey(a => a.RunId);           // Alert.RunId → Run.Id.
            alert.HasOne<Reading>().WithMany().HasForeignKey(a => a.ReadingId);   // Alert.ReadingId → Reading.Id.

            // UNIQUE ("ReadingId", "Metric") forbids duplicate detections of the same sensor on one
            // sample across overlapping analyzer passes.
            alert.HasIndex(a => new { a.ReadingId, a.Metric }).IsUnique();
        });

        // ------------------------------------------------------------
        // STEP 4: Seed three known machine IDs.
        // ------------------------------------------------------------

        // HasData describes seed rows for migrations.
        // The initial migration inserts these stable keys, matching the simulator's machine index
        // plus one.
        modelBuilder.Entity<Equipment>().HasData(
            new Equipment { Id = 1, Name = "Rig Alpha", Type = "Top drive" },
            new Equipment { Id = 2, Name = "Rig Bravo", Type = "Mud pump" },
            new Equipment { Id = 3, Name = "Rig Charlie", Type = "Draw works" });
    }
}
