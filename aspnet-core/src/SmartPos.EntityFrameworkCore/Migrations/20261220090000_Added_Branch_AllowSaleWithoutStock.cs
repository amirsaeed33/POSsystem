using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SmartPos.EntityFrameworkCore;

#nullable disable

namespace SmartPos.Migrations
{
    [DbContext(typeof(SmartPosDbContext))]
    [Migration("20261220090000_Added_Branch_AllowSaleWithoutStock")]
    public partial class Added_Branch_AllowSaleWithoutStock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[AppBranches]') AND name = N'AllowSaleWithoutStock')
BEGIN
    ALTER TABLE [AppBranches] ADD [AllowSaleWithoutStock] bit NOT NULL CONSTRAINT [DF_AppBranches_AllowSaleWithoutStock] DEFAULT 0;
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[AppBranches]') AND name = N'AllowSaleWithoutStock')
BEGIN
    DECLARE @constraintName sysname;
    SELECT @constraintName = dc.name
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    WHERE dc.parent_object_id = OBJECT_ID(N'[AppBranches]')
      AND c.name = N'AllowSaleWithoutStock';

    IF @constraintName IS NOT NULL
    BEGIN
        EXEC(N'ALTER TABLE [AppBranches] DROP CONSTRAINT [' + @constraintName + N']');
    END

    ALTER TABLE [AppBranches] DROP COLUMN [AllowSaleWithoutStock];
END
");
        }
    }
}
