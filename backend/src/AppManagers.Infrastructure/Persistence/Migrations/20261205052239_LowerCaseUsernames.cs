using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LowerCaseUsernames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // T19: chủ tiệm tạo bằng init trước bản này có thể có chữ hoa; đổi về chữ thường để bật được ràng buộc.
            // Hai tên chỉ khác hoa thường thì lệnh này lỗi vì trùng, migration dừng và không đổi gì
            migrationBuilder.Sql("UPDATE users SET username = lower(username) WHERE username <> lower(username);");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_username_lower_case",
                table: "users",
                sql: "username = lower(username)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_users_username_lower_case",
                table: "users");
        }
    }
}
