using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AtlasPay.Finance.Infrastructure.Migrations;

public partial class AddTraceContext : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
            migrationBuilder.AddColumn<string>(
                name: "trace_parent",
                table: "outbox_messages",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "trace_state",
                table: "outbox_messages",
                type: "text",
                nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
            migrationBuilder.DropColumn(name: "trace_parent", table: "outbox_messages");
            migrationBuilder.DropColumn(name: "trace_state", table: "outbox_messages");
    }
}
