using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuditLog.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "AuditEvents",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SequenceNumber = table.Column<long>(type: "bigint", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ResourceType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ResourceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TimestampUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    PreviousHash = table.Column<string>(type: "char(64)", nullable: false),
                    RecordHash = table.Column<string>(type: "char(64)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEvents", x => x.Id);
                    table.UniqueConstraint("AK_AuditEvents_SequenceNumber", x => x.SequenceNumber);
                });

            migrationBuilder.CreateTable(
                name: "AuditEventArchives",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SequenceNumber = table.Column<long>(type: "bigint", nullable: false),
                    ArchivedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    ArchivedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEventArchives", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditEventArchives_AuditEvents_SequenceNumber",
                        column: x => x.SequenceNumber,
                        principalSchema: "dbo",
                        principalTable: "AuditEvents",
                        principalColumn: "SequenceNumber",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditEventRedactions",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SequenceNumber = table.Column<long>(type: "bigint", nullable: false),
                    OriginalRecordHash = table.Column<string>(type: "char(64)", nullable: false),
                    RedactedPayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RedactedJsonPathsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RedactedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    RedactedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RedactionHash = table.Column<string>(type: "char(64)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEventRedactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditEventRedactions_AuditEvents_SequenceNumber",
                        column: x => x.SequenceNumber,
                        principalSchema: "dbo",
                        principalTable: "AuditEvents",
                        principalColumn: "SequenceNumber",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEventArchives_SequenceNumber",
                schema: "dbo",
                table: "AuditEventArchives",
                column: "SequenceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditEventRedactions_SequenceNumber",
                schema: "dbo",
                table: "AuditEventRedactions",
                column: "SequenceNumber");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_SequenceNumber",
                schema: "dbo",
                table: "AuditEvents",
                column: "SequenceNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditEventArchives",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AuditEventRedactions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AuditEvents",
                schema: "dbo");
        }
    }
}
