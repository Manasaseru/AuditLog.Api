using System;
using AuditLog.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuditLog.Api.Data;
public class AuditLogDbContext : DbContext
{
	public AuditLogDbContext(DbContextOptions<AuditLogDbContext> options) : base(options)
	{
	}

	public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<AuditEventArchive> AuditEventArchives => Set<AuditEventArchive>();

    public DbSet<AuditEventRedaction> AuditEventRedactions => Set<AuditEventRedaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		var entity = modelBuilder.Entity<AuditEvent>();
        entity.ToTable("AuditEvents", "dbo");

        entity.HasKey(e => e.Id);

        entity.Property(e => e.Id)
           .ValueGeneratedOnAdd();

        entity.Property(e => e.SequenceNumber)
            .IsRequired();

        entity.HasIndex(e => e.SequenceNumber)
            .IsUnique();

        entity.Property(e => e.EventType)
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(e => e.ActorId)
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(e => e.ResourceType)
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(e => e.ResourceId)
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(e => e.PayloadJson)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        entity.Property(e => e.TimestampUtc)
            .HasColumnType("datetime2(7)")
            .IsRequired();

        entity.Property(e => e.PreviousHash)
            .HasColumnType("char(64)")
            .IsRequired();

        entity.Property(e => e.RecordHash)
            .HasColumnType("char(64)")
            .IsRequired();

        var archive = modelBuilder.Entity<AuditEventArchive>();

        archive.ToTable("AuditEventArchives", "dbo");

        archive.HasKey(e => e.Id);

        archive.Property(e => e.SequenceNumber)
            .IsRequired();

        archive.HasIndex(e => e.SequenceNumber)
            .IsUnique();

        archive.Property(e => e.ArchivedAtUtc)
            .HasColumnType("datetime2(7)")
            .IsRequired();

        archive.Property(e => e.ArchivedBy)
            .HasMaxLength(100)
            .IsRequired();

        archive.Property(e => e.Reason)
            .HasMaxLength(1000)
            .IsRequired();

        archive.HasOne<AuditEvent>()
            .WithMany()
            .HasForeignKey(e => e.SequenceNumber)
            .HasPrincipalKey(e => e.SequenceNumber)
            .OnDelete(DeleteBehavior.Restrict);


        var redaction = modelBuilder.Entity<AuditEventRedaction>();

        redaction.ToTable("AuditEventRedactions", "dbo");

        redaction.HasKey(e => e.Id);

        redaction.Property(e => e.SequenceNumber)
            .IsRequired();

        redaction.Property(e => e.OriginalRecordHash)
            .HasColumnType("char(64)")
            .IsRequired();

        redaction.Property(e => e.RedactedPayloadJson)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        redaction.Property(e => e.RedactedJsonPathsJson)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        redaction.Property(e => e.RedactedAtUtc)
            .HasColumnType("datetime2(7)")
            .IsRequired();

        redaction.Property(e => e.RedactedBy)
            .HasMaxLength(100)
            .IsRequired();

        redaction.Property(e => e.Reason)
            .HasMaxLength(1000)
            .IsRequired();

        redaction.Property(e => e.RedactionHash)
            .HasColumnType("char(64)")
            .IsRequired();

        redaction.HasIndex(e => e.SequenceNumber);

        redaction.HasOne<AuditEvent>()
            .WithMany()
            .HasForeignKey(e => e.SequenceNumber)
            .HasPrincipalKey(e => e.SequenceNumber)
            .OnDelete(DeleteBehavior.Restrict);

        // SQLite-specific mappings for integration tests.
        // SQL Server mappings above remain unchanged.
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            entity.Property(e => e.PayloadJson)
                .HasColumnType("TEXT");

            entity.Property(e => e.TimestampUtc)
                .HasColumnType("TEXT");

            entity.Property(e => e.PreviousHash)
                .HasColumnType("TEXT");

            entity.Property(e => e.RecordHash)
                .HasColumnType("TEXT");

            archive.Property(e => e.ArchivedAtUtc)
                .HasColumnType("TEXT");

            redaction.Property(e => e.OriginalRecordHash)
                .HasColumnType("TEXT");

            redaction.Property(e => e.RedactedPayloadJson)
                .HasColumnType("TEXT");

            redaction.Property(e => e.RedactedJsonPathsJson)
                .HasColumnType("TEXT");

            redaction.Property(e => e.RedactedAtUtc)
                .HasColumnType("TEXT");

            redaction.Property(e => e.RedactionHash)
                .HasColumnType("TEXT");
        }
    }
}
