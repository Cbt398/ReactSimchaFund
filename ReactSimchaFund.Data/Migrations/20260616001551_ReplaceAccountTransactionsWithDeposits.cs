using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReactSimchaFund.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceAccountTransactionsWithDeposits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Deposits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContributorId = table.Column<int>(type: "int", nullable: false),
                    DepositDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Deposits", x => x.Id);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO Deposits (ContributorId, DepositDate, Amount, Description)
                SELECT ContributorId, TransactionDate, Amount, Description
                FROM AccountTransactions
                WHERE Amount > 0
                """);

            migrationBuilder.DropTable(
                name: "AccountTransactions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ContributorId = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    SimchaId = table.Column<int>(type: "int", nullable: true),
                    TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountTransactions", x => x.Id);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO AccountTransactions (ContributorId, SimchaId, TransactionDate, Amount, Description)
                SELECT ContributorId, NULL, DepositDate, Amount, Description
                FROM Deposits
                """);

            migrationBuilder.DropTable(
                name: "Deposits");
        }
    }
}
