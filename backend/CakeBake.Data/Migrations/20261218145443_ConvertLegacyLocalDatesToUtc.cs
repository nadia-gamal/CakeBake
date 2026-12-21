// This migration must run ONCE, before new orders are written by the task 8 code.
// It assumes the old data was written in Egypt local time.
// Values inside the daylight-saving transition hour (nonexistent or ambiguous local times at the transition midnight) may shift by one hour; this is accepted.
using CakeBake.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CakeBake.Data.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261218145443_ConvertLegacyLocalDatesToUtc")]
    public partial class ConvertLegacyLocalDatesToUtc : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COALESCE(TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')), 0) < 13
                    OR NOT EXISTS (SELECT 1 FROM sys.time_zone_info WHERE name = 'Egypt Standard Time')
                BEGIN
                    ;THROW 50001, 'ConvertLegacyLocalDatesToUtc requires SQL Server 2016 or later and the Egypt Standard Time time zone.', 1;
                END;

                UPDATE [Orders]
                SET [OrderDate] = CAST(([OrderDate] AT TIME ZONE 'Egypt Standard Time') AT TIME ZONE 'UTC' AS datetime2)
                WHERE [OrderDate] IS NOT NULL;

                UPDATE [ContactMessages]
                SET [SentAt] = CAST(([SentAt] AT TIME ZONE 'Egypt Standard Time') AT TIME ZONE 'UTC' AS datetime2)
                WHERE [SentAt] IS NOT NULL;

                UPDATE [Carts]
                SET [CreatedAt] = CAST(([CreatedAt] AT TIME ZONE 'Egypt Standard Time') AT TIME ZONE 'UTC' AS datetime2)
                WHERE [CreatedAt] IS NOT NULL;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COALESCE(TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')), 0) < 13
                    OR NOT EXISTS (SELECT 1 FROM sys.time_zone_info WHERE name = 'Egypt Standard Time')
                BEGIN
                    ;THROW 50001, 'ConvertLegacyLocalDatesToUtc requires SQL Server 2016 or later and the Egypt Standard Time time zone.', 1;
                END;

                UPDATE [Orders]
                SET [OrderDate] = CAST(([OrderDate] AT TIME ZONE 'UTC') AT TIME ZONE 'Egypt Standard Time' AS datetime2)
                WHERE [OrderDate] IS NOT NULL;

                UPDATE [ContactMessages]
                SET [SentAt] = CAST(([SentAt] AT TIME ZONE 'UTC') AT TIME ZONE 'Egypt Standard Time' AS datetime2)
                WHERE [SentAt] IS NOT NULL;

                UPDATE [Carts]
                SET [CreatedAt] = CAST(([CreatedAt] AT TIME ZONE 'UTC') AT TIME ZONE 'Egypt Standard Time' AS datetime2)
                WHERE [CreatedAt] IS NOT NULL;
                """);
        }
    }
}
