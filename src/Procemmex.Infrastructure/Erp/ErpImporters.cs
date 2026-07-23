using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Data.SqlClient;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Infrastructure.Erp;

internal static class ErpSettings
{
    public static JsonElement Get(IIndustrialData db, Guid? id, ErpConnectorType type) { var item = id.HasValue ? db.ErpIntegrationSettings.FirstOrDefault(x => x.Id == id) : db.ErpIntegrationSettings.FirstOrDefault(x => x.ConnectorType == type && x.IsEnabled); if (item is null) throw new DomainException("No existe una configuración ERP habilitada para el conector."); return JsonDocument.Parse(item.ConfigurationJson).RootElement.Clone(); }
    public static string Required(this JsonElement json, string name) => json.TryGetProperty(name, out var value) && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString()! : throw new DomainException($"Falta '{name}' en ConfigurationJson.");
}
public sealed class CsvErpOrderImporter : IErpOrderImporter
{
    public string Type => "csv";
    public async Task<IReadOnlyList<ErpOrderDto>> ImportAsync(ErpImportRequest request, CancellationToken ct) { if (request.File is null) throw new DomainException("Se requiere un archivo CSV."); using var reader = new StreamReader(request.File, leaveOpen: true); var cfg = new CsvConfiguration(CultureInfo.InvariantCulture) { PrepareHeaderForMatch = x => x.Header.Trim().ToLowerInvariant(), MissingFieldFound = null, HeaderValidated = null }; using var csv = new CsvReader(reader, cfg); var list = new List<ErpOrderDto>(); await csv.ReadAsync(); csv.ReadHeader(); while (await csv.ReadAsync()) { ct.ThrowIfCancellationRequested(); list.Add(new(csv.GetField("erpordernumber") ?? "", csv.GetField("partnumber") ?? "", csv.GetField("partdescription") ?? "", csv.GetField<int>("requiredquantity"), csv.TryGetField<DateTimeOffset>("duedate", out var due) ? due : null)); } return list; }
}
public sealed class XlsxErpOrderImporter : IErpOrderImporter
{
    public string Type => "xlsx";
    public Task<IReadOnlyList<ErpOrderDto>> ImportAsync(ErpImportRequest request, CancellationToken ct) { if (request.File is null) throw new DomainException("Se requiere un archivo XLSX."); using var book = new XLWorkbook(request.File); var sheet = book.Worksheet(1); var first = sheet.FirstRowUsed() ?? throw new DomainException("El archivo XLSX está vacío."); var headers = first.CellsUsed().ToDictionary(x => x.GetString().Trim().ToLowerInvariant(), x => x.Address.ColumnNumber); int Col(string name) => headers.TryGetValue(name, out var value) ? value : throw new DomainException($"Falta la columna {name}."); var list = new List<ErpOrderDto>(); foreach (var row in sheet.RowsUsed().Skip(1)) { ct.ThrowIfCancellationRequested(); DateTimeOffset? due = row.Cell(Col("duedate")).TryGetValue<DateTime>(out var d) ? new DateTimeOffset(d) : null; list.Add(new(row.Cell(Col("erpordernumber")).GetString(), row.Cell(Col("partnumber")).GetString(), row.Cell(Col("partdescription")).GetString(), row.Cell(Col("requiredquantity")).GetValue<int>(), due)); } return Task.FromResult<IReadOnlyList<ErpOrderDto>>(list); }
}
public sealed class ApiErpOrderImporter(IHttpClientFactory clients, IIndustrialData db) : IErpOrderImporter
{
    public string Type => "api";
    public async Task<IReadOnlyList<ErpOrderDto>> ImportAsync(ErpImportRequest request, CancellationToken ct) { var cfg = ErpSettings.Get(db, request.SettingId, ErpConnectorType.Api); using var message = new HttpRequestMessage(HttpMethod.Get, cfg.Required("url")); if (cfg.TryGetProperty("apiKey", out var key)) message.Headers.TryAddWithoutValidation("X-Api-Key", key.GetString()); using var response = await clients.CreateClient("erp").SendAsync(message, ct); response.EnsureSuccessStatusCode(); return await response.Content.ReadFromJsonAsync<List<ErpOrderDto>>(cancellationToken: ct) ?? []; }
}
public sealed class SqlErpOrderImporter(IIndustrialData db) : IErpOrderImporter
{
    public string Type => "sql";
    public async Task<IReadOnlyList<ErpOrderDto>> ImportAsync(ErpImportRequest request, CancellationToken ct) { var cfg = ErpSettings.Get(db, request.SettingId, ErpConnectorType.Sql); await using var connection = new SqlConnection(cfg.Required("connectionString")); await connection.OpenAsync(ct); await using var command = new SqlCommand(cfg.Required("query"), connection) { CommandTimeout = 60 }; await using var reader = await command.ExecuteReaderAsync(ct); var rows = new List<ErpOrderDto>(); while (await reader.ReadAsync(ct)) rows.Add(new(reader.GetString(reader.GetOrdinal("ErpOrderNumber")), reader.GetString(reader.GetOrdinal("PartNumber")), reader.GetString(reader.GetOrdinal("PartDescription")), reader.GetInt32(reader.GetOrdinal("RequiredQuantity")), reader.IsDBNull(reader.GetOrdinal("DueDate")) ? null : reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("DueDate")))); return rows; }
}
