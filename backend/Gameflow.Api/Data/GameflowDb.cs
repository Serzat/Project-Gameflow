using Gameflow.Api.Accounts;
using Gameflow.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Data;

public class GameflowDb(DbContextOptions<GameflowDb> options) : IdentityDbContext<User>(options)
{
    public DbSet<Beslissingen> beslissingen { get; set; }
    public DbSet<TeamStats>  teamStats { get; set; }
    public DbSet<ResortStartprofiel> ResortStartprofielen => Set<ResortStartprofiel>();

    public DbSet<Spelinstelling> Spelinstellingen => Set<Spelinstelling>();

    public DbSet<TeamStand> TeamStanden => Set<TeamStand>();

    public DbSet<SpelEvent> SpelEvents => Set<SpelEvent>();

    public DbSet<SpelEventEffect> SpelEventEffecten => Set<SpelEventEffect>();

    public DbSet<RondeTrekking> RondeTrekkingen => Set<RondeTrekking>();

    public DbSet<Doel> Doelen => Set<Doel>();
    public DbSet<BehaaldDoel> BehaaldeDoelen => Set<BehaaldDoel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Nodig voor de tabellen van Identity. Niet weghalen!
        base.OnModelCreating(modelBuilder);

        // ===== Startprofielen =====

        modelBuilder.Entity<ResortStartprofiel>()
            .HasIndex(p => new { p.Modus, p.ResortType })
            .IsUnique();

        modelBuilder.Entity<ResortStartprofiel>().Property(p => p.Startbudget).HasPrecision(10, 2);
        modelBuilder.Entity<ResortStartprofiel>().Property(p => p.Kamerprijs).HasPrecision(10, 2);

        // ===== Spelinstelling =====

        modelBuilder.Entity<Spelinstelling>().Property(s => s.KansGlobaal).HasPrecision(3, 2);
        modelBuilder.Entity<Spelinstelling>().Property(s => s.KansIndividueel).HasPrecision(3, 2);

        // ===== Teamstanden per ronde =====

        modelBuilder.Entity<TeamStand>()
            .HasIndex(t => new { t.CompetitieId, t.ResortType, t.RondeNummer })
            .IsUnique();

        // ===== Beslissingen =====

        // Eén rij per team per ronde per competitie: de database weigert een tweede rij
        modelBuilder.Entity<Beslissingen>()
            .HasIndex(b => new { b.CompetitieId, b.ResortType, b.RondeNummer })
            .IsUnique();

        modelBuilder.Entity<TeamStand>().Property(t => t.Budget).HasPrecision(12, 2);
        modelBuilder.Entity<TeamStand>().Property(t => t.Kamerprijs).HasPrecision(10, 2);
        modelBuilder.Entity<TeamStand>().Property(t => t.Winst).HasPrecision(12, 2);

        modelBuilder.Entity<TeamStand>().Property(t => t.Marktaandeel).HasPrecision(5, 2);
        modelBuilder.Entity<TeamStand>().Property(t => t.Omzet).HasPrecision(12, 2);
        modelBuilder.Entity<TeamStand>().Property(t => t.Kosten).HasPrecision(12, 2);
        modelBuilder.Entity<TeamStand>().Property(t => t.Rondescore).HasPrecision(5, 1);

        // ===== Events en hun effecten =====

        // De titel is uniek, zo kan de seeder een event terugvinden
        modelBuilder.Entity<SpelEvent>()
            .HasIndex(e => e.Titel)
            .IsUnique();

        modelBuilder.Entity<SpelEvent>()
            .HasMany(e => e.Effecten)
            .WithOne(f => f.SpelEvent)
            .HasForeignKey(f => f.SpelEventId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SpelEvent>().Property(e => e.ImpactBeach).HasPrecision(3, 2);
        modelBuilder.Entity<SpelEvent>().Property(e => e.ImpactWinter).HasPrecision(3, 2);
        modelBuilder.Entity<SpelEvent>().Property(e => e.ImpactCruise).HasPrecision(3, 2);
        modelBuilder.Entity<SpelEvent>().Property(e => e.ImpactCity).HasPrecision(3, 2);

        modelBuilder.Entity<SpelEventEffect>().Property(f => f.Waarde).HasPrecision(12, 2);

        // ===== Lotingen per ronde =====

        // Per ronde maar één loting per doel ("alle" of een resorttype)
        modelBuilder.Entity<RondeTrekking>()
            .HasIndex(r => new { r.CompetitieId, r.RondeNummer, r.Doel })
            .IsUnique();

        // Wordt een event uit events.json gehaald? Dan blijft de loting bestaan, zonder event
        modelBuilder.Entity<RondeTrekking>()
            .HasOne(r => r.SpelEvent)
            .WithMany()
            .HasForeignKey(r => r.SpelEventId)
            .OnDelete(DeleteBehavior.SetNull);

        // ===== Doelen =====

        // Per modus, resorttype en level een genummerde lijst
        modelBuilder.Entity<Doel>()
            .HasIndex(d => new { d.Modus, d.ResortType, d.Level, d.Volgorde })
            .IsUnique();

        modelBuilder.Entity<Doel>().Property(d => d.Doelwaarde).HasPrecision(12, 2);

        // ===== Behaalde doelen =====

        // Elk doel kan een team maar één keer halen
        modelBuilder.Entity<BehaaldDoel>()
            .HasIndex(b => new { b.CompetitieId, b.ResortType, b.DoelId })
            .IsUnique();

        // Wordt een doel uit doelen.json gehaald? Dan verdwijnt het "behaald" ook
        modelBuilder.Entity<BehaaldDoel>()
            .HasOne(b => b.Doel)
            .WithMany()
            .HasForeignKey(b => b.DoelId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}