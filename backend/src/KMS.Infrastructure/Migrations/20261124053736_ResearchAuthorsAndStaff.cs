using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ResearchAuthorsAndStaff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ScientificActivities_Category",
                table: "ScientificActivities");

            migrationBuilder.AddColumn<DateOnly>(
                name: "BirthDate",
                table: "Teachers",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "EmploymentStart",
                table: "Teachers",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CoauthorIds",
                table: "ScientificActivities",
                type: "nvarchar(max)",
                nullable: false,
                defaultValueSql: "N'[]'");

            migrationBuilder.AddColumn<DateOnly>(
                name: "BirthDate",
                table: "AspNetUsers",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "EmploymentStart",
                table: "AspNetUsers",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StaffName",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ScientificActivities_Category",
                table: "ScientificActivities",
                sql: "[Category] IN ('Article','Conference','Project','Grant','MethodicalGuide','MethodicalInstruction','TeachingAid','Book')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ScientificActivities_Category",
                table: "ScientificActivities");

            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "Teachers");

            migrationBuilder.DropColumn(
                name: "EmploymentStart",
                table: "Teachers");

            migrationBuilder.DropColumn(
                name: "CoauthorIds",
                table: "ScientificActivities");

            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "EmploymentStart",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "StaffName",
                table: "AspNetUsers");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ScientificActivities_Category",
                table: "ScientificActivities",
                sql: "[Category] IN ('Article','Conference','Project','Grant','MethodicalGuide')");
        }
    }
}
