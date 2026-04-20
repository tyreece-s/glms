using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GLMS.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFileFieldsToServiceRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OriginalFileName",
                table: "ServiceRequests",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StoredFileName",
                table: "ServiceRequests",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OriginalFileName",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "StoredFileName",
                table: "ServiceRequests");
        }
    }
}
