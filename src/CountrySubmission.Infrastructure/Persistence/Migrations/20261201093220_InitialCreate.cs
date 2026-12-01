using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CountrySubmission.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Countries",
                columns: table => new
                {
                    Code = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "DocumentContents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Data = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentContents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserName = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    DisplayName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Recipients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CountryCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Organization = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Recipients_Countries_CountryCode",
                        column: x => x.CountryCode,
                        principalTable: "Countries",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CountryMemberships",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CountryCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CountryMemberships", x => new { x.UserId, x.CountryCode });
                    table.ForeignKey(
                        name: "FK_CountryMemberships_Countries_CountryCode",
                        column: x => x.CountryCode,
                        principalTable: "Countries",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CountryMemberships_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Submissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CountryCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AssignedReviewerId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ApprovedSnapshotId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    Distribution_DistributedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Distribution_DistributedBy = table.Column<Guid>(type: "TEXT", nullable: true),
                    Distribution_RecipientId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Distribution_SnapshotId = table.Column<Guid>(type: "TEXT", nullable: true),
                    WorkingDocument_ContentId = table.Column<Guid>(type: "TEXT", nullable: true),
                    WorkingDocument_ContentType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    WorkingDocument_FileName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    WorkingDocument_Sha256Hash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    WorkingDocument_SizeBytes = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Submissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Submissions_Countries_CountryCode",
                        column: x => x.CountryCode,
                        principalTable: "Countries",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Submissions_Users_AssignedReviewerId",
                        column: x => x.AssignedReviewerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Submissions_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SubmissionVersion = table.Column<int>(type: "INTEGER", nullable: false),
                    Action = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    ActorId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FromStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    ToStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    SnapshotId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ContentId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ReviewerId = table.Column<Guid>(type: "TEXT", nullable: true),
                    RecipientId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Comment = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditEntries_Submissions_SubmissionId",
                        column: x => x.SubmissionId,
                        principalTable: "Submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AuditEntries_Users_ActorId",
                        column: x => x.ActorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DocumentSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    SubmittedBy = table.Column<Guid>(type: "TEXT", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Document_ContentId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Document_ContentType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Document_FileName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    Document_Sha256Hash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Document_SizeBytes = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DocumentSnapshots_Submissions_SubmissionId",
                        column: x => x.SubmissionId,
                        principalTable: "Submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentSnapshots_Users_SubmittedBy",
                        column: x => x.SubmittedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Countries",
                columns: new[] { "Code", "Name" },
                values: new object[,]
                {
                    { "NRL", "Republic of Northland" },
                    { "SMR", "Southmere Federation" }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "DisplayName", "UserName" },
                values: new object[,]
                {
                    { new Guid("a1000000-0000-0000-0000-000000000001"), "Northland Editor One", "north.editor1" },
                    { new Guid("a1000000-0000-0000-0000-000000000002"), "Northland Editor Two", "north.editor2" },
                    { new Guid("a1000000-0000-0000-0000-000000000003"), "Northland Reviewer One", "north.reviewer1" },
                    { new Guid("a1000000-0000-0000-0000-000000000004"), "Northland Reviewer Two", "north.reviewer2" },
                    { new Guid("a1000000-0000-0000-0000-000000000005"), "Southmere Editor", "south.editor" },
                    { new Guid("a1000000-0000-0000-0000-000000000006"), "Southmere Reviewer", "south.reviewer" },
                    { new Guid("a1000000-0000-0000-0000-000000000007"), "Dual Role User", "dual.role" },
                    { new Guid("a1000000-0000-0000-0000-000000000008"), "User Without Country Access", "no.access" }
                });

            migrationBuilder.InsertData(
                table: "CountryMemberships",
                columns: new[] { "CountryCode", "UserId", "Role" },
                values: new object[,]
                {
                    { "NRL", new Guid("a1000000-0000-0000-0000-000000000001"), "Editor" },
                    { "NRL", new Guid("a1000000-0000-0000-0000-000000000002"), "Editor" },
                    { "NRL", new Guid("a1000000-0000-0000-0000-000000000003"), "Reviewer" },
                    { "NRL", new Guid("a1000000-0000-0000-0000-000000000004"), "Reviewer" },
                    { "SMR", new Guid("a1000000-0000-0000-0000-000000000005"), "Editor" },
                    { "SMR", new Guid("a1000000-0000-0000-0000-000000000006"), "Reviewer" },
                    { "NRL", new Guid("a1000000-0000-0000-0000-000000000007"), "Reviewer" },
                    { "SMR", new Guid("a1000000-0000-0000-0000-000000000007"), "Editor" }
                });

            migrationBuilder.InsertData(
                table: "Recipients",
                columns: new[] { "Id", "CountryCode", "Name", "Organization" },
                values: new object[,]
                {
                    { new Guid("b1000000-0000-0000-0000-000000000001"), "NRL", "Budget Directorate", "Northland Ministry of Finance" },
                    { new Guid("b1000000-0000-0000-0000-000000000002"), "NRL", "Strategy Unit", "Northland National Planning Office" },
                    { new Guid("b1000000-0000-0000-0000-000000000003"), "SMR", "Treasury Division", "Southmere Ministry of Finance" },
                    { new Guid("b1000000-0000-0000-0000-000000000004"), "SMR", "Programme Office", "Southmere Ministry of Health" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_ActorId",
                table: "AuditEntries",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_SubmissionId_SubmissionVersion",
                table: "AuditEntries",
                columns: new[] { "SubmissionId", "SubmissionVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CountryMemberships_CountryCode_Role",
                table: "CountryMemberships",
                columns: new[] { "CountryCode", "Role" });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSnapshots_SubmissionId_Version",
                table: "DocumentSnapshots",
                columns: new[] { "SubmissionId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSnapshots_SubmittedBy",
                table: "DocumentSnapshots",
                column: "SubmittedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Recipients_CountryCode",
                table: "Recipients",
                column: "CountryCode");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_AssignedReviewerId",
                table: "Submissions",
                column: "AssignedReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_CountryCode",
                table: "Submissions",
                column: "CountryCode");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_CreatedBy",
                table: "Submissions",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Users_UserName",
                table: "Users",
                column: "UserName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditEntries");

            migrationBuilder.DropTable(
                name: "CountryMemberships");

            migrationBuilder.DropTable(
                name: "DocumentContents");

            migrationBuilder.DropTable(
                name: "DocumentSnapshots");

            migrationBuilder.DropTable(
                name: "Recipients");

            migrationBuilder.DropTable(
                name: "Submissions");

            migrationBuilder.DropTable(
                name: "Countries");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
