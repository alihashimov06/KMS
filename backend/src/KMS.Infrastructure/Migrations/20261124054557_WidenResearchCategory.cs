using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class WidenResearchCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint("CK_ScientificActivities_Category", "ScientificActivities");
            migrationBuilder.AlterColumn<string>(
                name: "Category",
                table: "ScientificActivities",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);
            migrationBuilder.AddCheckConstraint("CK_ScientificActivities_Category", "ScientificActivities",
                "[Category] IN ('Article','Conference','Project','Grant','MethodicalGuide','MethodicalInstruction','TeachingAid','Book')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint("CK_ScientificActivities_Category", "ScientificActivities");
            migrationBuilder.AlterColumn<string>(
                name: "Category",
                table: "ScientificActivities",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);
            migrationBuilder.AddCheckConstraint("CK_ScientificActivities_Category", "ScientificActivities",
                "[Category] IN ('Article','Conference','Project','Grant','MethodicalGuide','MethodicalInstruction','TeachingAid','Book')");
        }
    }
}
