using Microsoft.AspNetCore.Mvc;
using Procemmex.Application;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/erp/orders")]
public sealed class ErpController(ErpImportService importer) : ControllerBase
{
    [HttpPost("import")]
    [RequestSizeLimit(25_000_000)]
    public async Task<object> Import([FromForm] ErpImportForm request, CancellationToken ct)
    {
        await using var stream = request.File?.OpenReadStream();
        var count = await importer.ImportAsync(
            new ErpImportRequest(request.ConnectorType, stream, request.File?.FileName, request.SettingId),
            ct);

        return new { ImportedOrUpdated = count };
    }
}

public sealed class ErpImportForm
{
    public string ConnectorType { get; init; } = "Csv";
    public IFormFile? File { get; init; }
    public Guid? SettingId { get; init; }
}
