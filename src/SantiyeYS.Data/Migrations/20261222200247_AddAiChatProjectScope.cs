using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SantiyeYS.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAiChatProjectScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ProjectId",
                table: "AiChatLogs",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProjectId",
                table: "AiChatLogs");
        }
    }
}
