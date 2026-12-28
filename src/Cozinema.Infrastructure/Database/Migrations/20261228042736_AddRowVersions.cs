using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cozinema.Infrastructure.Database.Migrations
{
    /// <summary>
    /// Nothing changes in the database: every table already has the xmin column. Only the model starts to use it.
    /// </summary>
    public partial class AddRowVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
