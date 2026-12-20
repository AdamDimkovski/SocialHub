using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_user_id",
                table: "refresh_tokens");

            migrationBuilder.RenameIndex(
                name: "IX_user_id",
                table: "refresh_tokens",
                newName: "IX_refresh_user_id");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "email_verified_at",
                table: "users",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "verification_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "text", nullable: false),
                    purpose = table.Column<string>(type: "text", nullable: false),
                    email = table.Column<string>(type: "citext", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    used_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_verification_tokens", x => x.id);
                    table.CheckConstraint("chk_purpose_states", "purpose IN ('email_verification', 'password_reset')");
                    table.CheckConstraint("CK_email_length", "LENGTH(email) BETWEEN 3 AND 100");
                    table.CheckConstraint("CK_token_hash_length", "LENGTH(token_hash) = 44");
                    table.ForeignKey(
                        name: "fk_verification_tokens_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "idx_users_unverified_created_at",
                table: "users",
                column: "created_at",
                filter: "email_verified_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "idx_verification_user_purpose_active",
                table: "verification_tokens",
                columns: new[] { "user_id", "purpose" },
                filter: "used_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_verification_email",
                table: "verification_tokens",
                column: "email");

            migrationBuilder.CreateIndex(
                name: "IX_verification_hash",
                table: "verification_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_verification_user_id",
                table: "verification_tokens",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_refresh_user_id",
                table: "refresh_tokens",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_refresh_user_id",
                table: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "verification_tokens");

            migrationBuilder.DropIndex(
                name: "idx_users_unverified_created_at",
                table: "users");

            migrationBuilder.DropColumn(
                name: "email_verified_at",
                table: "users");

            migrationBuilder.RenameIndex(
                name: "IX_refresh_user_id",
                table: "refresh_tokens",
                newName: "IX_user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_user_id",
                table: "refresh_tokens",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
