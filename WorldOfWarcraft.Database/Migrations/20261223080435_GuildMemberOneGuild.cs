using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorldOfWarcraft.Database.Migrations
{
    /// <inheritdoc />
    public partial class GuildMemberOneGuild : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GuildMember_IdCharacter",
                table: "GuildMember");

            migrationBuilder.DropIndex(
                name: "UQ_GuildMember_Character",
                table: "GuildMember");

            migrationBuilder.CreateIndex(
                name: "IX_GuildMember_IdGuild",
                table: "GuildMember",
                column: "IdGuild");

            migrationBuilder.CreateIndex(
                name: "UQ_GuildMember_Character",
                table: "GuildMember",
                column: "IdCharacter",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GuildMember_IdGuild",
                table: "GuildMember");

            migrationBuilder.DropIndex(
                name: "UQ_GuildMember_Character",
                table: "GuildMember");

            migrationBuilder.CreateIndex(
                name: "IX_GuildMember_IdCharacter",
                table: "GuildMember",
                column: "IdCharacter");

            migrationBuilder.CreateIndex(
                name: "UQ_GuildMember_Character",
                table: "GuildMember",
                columns: new[] { "IdGuild", "IdCharacter" },
                unique: true);
        }
    }
}
