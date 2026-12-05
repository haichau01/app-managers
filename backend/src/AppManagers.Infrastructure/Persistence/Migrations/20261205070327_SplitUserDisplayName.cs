using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SplitUserDisplayName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Mục 9.3 (1.15, T26): ten_hien_thi thay bằng ho_dem và ten_rieng. Thêm cột trước, chép tên cũ, rồi mới xoá cột cũ
            migrationBuilder.AddColumn<string>(
                name: "first_name",
                table: "users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "last_name",
                table: "users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            // Chữ cuối là tên, phần trước là họ và tên đệm ("Nguyễn Văn Lan" → "Nguyễn Văn" + "Lan"); một chữ thì họ là NULL.
            // Cắt còn 50 ký tự vì tên cũ dài tới 100. Chủ tiệm sửa lại ở M20 nếu tách chưa đúng
            migrationBuilder.Sql("""
                UPDATE users
                SET first_name = left(regexp_replace(btrim(display_name), '^.*\s', ''), 50),
                    last_name = NULLIF(btrim(left(regexp_replace(btrim(display_name), '\s*\S+$', ''), 50)), '');
                """);

            // Tên cũ trống (không có CHECK trước bản này) thì lấy tên đăng nhập, để cột tên bắt buộc không bị trống
            migrationBuilder.Sql("UPDATE users SET first_name = username WHERE btrim(first_name) = '';");

            migrationBuilder.AlterColumn<string>(
                name: "first_name",
                table: "users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "display_name",
                table: "users");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_first_name_not_blank",
                table: "users",
                sql: "btrim(first_name) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_last_name_not_blank",
                table: "users",
                sql: "last_name IS NULL OR btrim(last_name) <> ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_users_first_name_not_blank",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_last_name_not_blank",
                table: "users");

            migrationBuilder.AddColumn<string>(
                name: "display_name",
                table: "users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            // Ghép lại như User.ComposeFullName: họ, dấu cách, tên. Họ và tên mỗi phần tối đa 50 nên có thể ra 101 ký tự: cắt còn 100.
            // Bỏ DEFAULT tạm dùng để thêm cột, cho giống cấu trúc của migration trước
            migrationBuilder.Sql("UPDATE users SET display_name = left(concat_ws(' ', last_name, first_name), 100);");
            migrationBuilder.Sql("ALTER TABLE users ALTER COLUMN display_name DROP DEFAULT;");

            migrationBuilder.DropColumn(
                name: "first_name",
                table: "users");

            migrationBuilder.DropColumn(
                name: "last_name",
                table: "users");
        }
    }
}
