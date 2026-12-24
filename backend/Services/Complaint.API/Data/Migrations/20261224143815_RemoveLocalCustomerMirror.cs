using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Complaint.API.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLocalCustomerMirror : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomerDisplayName",
                table: "Complaints",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE complaint
                SET CustomerDisplayName = customer.DisplayName
                FROM Complaints AS complaint
                INNER JOIN Customers AS customer
                    ON customer.CustomerId = complaint.CustomerId
                WHERE complaint.CustomerDisplayName IS NULL;
                """);

            migrationBuilder.DropTable(
                name: "Customers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.CustomerId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_DisplayName",
                table: "Customers",
                column: "DisplayName");

            migrationBuilder.Sql(
                """
                INSERT INTO Customers (CustomerId, DisplayName, IsActive, UpdatedAtUtc)
                SELECT CustomerId, MAX(CustomerDisplayName), 1, GETUTCDATE()
                FROM Complaints
                WHERE CustomerDisplayName IS NOT NULL
                GROUP BY CustomerId;
                """);

            migrationBuilder.DropColumn(
                name: "CustomerDisplayName",
                table: "Complaints");
        }
    }
}
