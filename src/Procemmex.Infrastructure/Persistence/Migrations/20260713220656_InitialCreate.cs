using System.Reflection;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Procemmex.Infrastructure.Persistence.Migrations;

[DbContext(typeof(IndustrialDbContext))]
[Migration("20260713220656_InitialCreate")]
public sealed class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Procemmex.LegacyInitial.sql") ?? throw new InvalidOperationException("No se encontró el esquema inicial legado."); using var reader = new StreamReader(stream); var script = reader.ReadToEnd();
        foreach (var batch in System.Text.RegularExpressions.Regex.Split(script, @"^GO\s*$", System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            if (!batch.Contains("InitialLegacy", StringComparison.Ordinal) || batch.Contains("INSERT INTO [__EFMigrationsHistory]", StringComparison.OrdinalIgnoreCase)) continue;
            var begin = batch.IndexOf("BEGIN", StringComparison.OrdinalIgnoreCase); var end = batch.LastIndexOf("END;", StringComparison.OrdinalIgnoreCase); if (begin < 0 || end <= begin) continue; var sql = batch[(begin + 5)..end].Trim(); if (sql.Length > 0) migrationBuilder.Sql(sql);
        }
    }
    protected override void Down(MigrationBuilder migrationBuilder) => throw new NotSupportedException("La reversión del esquema inicial debe realizarse desde un respaldo de SQL Server.");
}
