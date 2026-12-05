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
    }
}
