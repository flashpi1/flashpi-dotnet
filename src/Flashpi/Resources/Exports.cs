using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Flashpi.Internal;
using Flashpi.Models;

namespace Flashpi.Resources;

/// <summary>
/// Bulk exports: a ZIP with the authorized XML and the RIDE (PDF) of every authorized document of
/// one issuer and mode between two issue dates, plus <c>index.csv</c>. Flashpi builds it in the
/// background: follow it with the <c>export.completed</c> and <c>export.failed</c> webhooks or with
/// <see cref="GetAsync"/>, then ask for its download link. Creating one needs an API key with
/// read_write access; any key of the mode can read them.
/// </summary>
public sealed class Exports
{
    private const string Collection = "/v1/exports";
    private const string Item = "/v1/exports/{}";

    private readonly Engine _engine;

    internal Exports(Engine engine)
    {
        _engine = engine;
        WithResponse = new ExportsWithResponse(engine);
    }

    /// <summary>The same methods, returning an <see cref="ApiResponse{T}"/> with the HTTP answer and the request id.</summary>
    public ExportsWithResponse WithResponse { get; }

    /// <summary>
    /// Queues an export of the issuer's documents of the API key's mode whose issue date falls
    /// between two dates (Ecuador calendar dates, both inclusive, at most one year, none after
    /// today). It starts <c>queued</c>. Each issuer has at most one export of each mode queued or
    /// being built (409 <c>export_in_progress</c>). Exports use no credits.
    /// </summary>
    /// <param name="body">The issuer and the dates.</param>
    /// <param name="options">Options of this call.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public async Task<Export> CreateAsync(CreateExport body, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        (await WithResponse.CreateAsync(body, options, cancellationToken).ConfigureAwait(false)).Data;

    /// <summary>Lists the exports of the key's mode, newest first, optionally by issuer or status.</summary>
    /// <param name="parameters">Filters and page size.</param>
    /// <param name="options">Options of every page's request.</param>
    /// <param name="cancellationToken">Cancels every page's request.</param>
    public Paginator<Export> ListAsync(ExportListParams? parameters = null, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        _engine.List<ExportList, Export>(ListSpec(parameters, options), cancellationToken);

    /// <summary>Retrieves an export, with its status and progress.</summary>
    /// <param name="exportId">The export's id.</param>
    /// <param name="options">Options of this call.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public async Task<Export> GetAsync(string exportId, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        (await WithResponse.GetAsync(exportId, options, cancellationToken).ConfigureAwait(false)).Data;

    /// <summary>
    /// A link to the ZIP of a completed export, straight from storage: it works for 5 minutes (a
    /// download that started finishes), so ask for a new one whenever you need it, until the export
    /// expires 7 days after it was built. Fetch it with a plain HTTP client and no
    /// <c>Authorization</c> header: the API key must never go to the storage, which also refuses a
    /// second kind of authentication. Fails with 409 <c>export_not_ready</c> while the export is
    /// queued or being built, or after it failed, and with 410 <c>export_expired</c> once its ZIP
    /// was deleted.
    /// </summary>
    /// <param name="exportId">The export's id.</param>
    /// <param name="options">Options of this call.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public async Task<ExportDownload> GetDownloadLinkAsync(string exportId, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        (await WithResponse.GetDownloadLinkAsync(exportId, options, cancellationToken).ConfigureAwait(false)).Data;

    internal static RequestSpec ListSpec(ExportListParams? parameters, RequestOptions? options) =>
        new() { Method = HttpMethod.Get, Path = Collection, Query = Json.Query(parameters), Options = options };

    internal static RequestSpec CreateSpec(CreateExport body, RequestOptions? options) =>
        new() { Method = HttpMethod.Post, Path = Collection, Body = Json.Serialize(Checked.Body(body)), Options = options };

    internal static RequestSpec GetSpec(string exportId, RequestOptions? options) =>
        new() { Method = HttpMethod.Get, Path = Paths.Of(Item, exportId), Options = options };

    internal static RequestSpec DownloadLinkSpec(string exportId, RequestOptions? options) =>
        new() { Method = HttpMethod.Get, Path = Paths.Of(Item + "/download", exportId), Options = options };
}

/// <summary>The methods of <see cref="Exports"/>, returning the HTTP answer too.</summary>
public sealed class ExportsWithResponse
{
    private readonly Engine _engine;

    internal ExportsWithResponse(Engine engine) => _engine = engine;

    /// <inheritdoc cref="Exports.CreateAsync"/>
    public async Task<ApiResponse<Export>> CreateAsync(CreateExport body, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        await _engine.JsonAsync<Export>(Exports.CreateSpec(body, options), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc cref="Exports.ListAsync"/>
    public async Task<ApiResponse<Page<Export>>> ListAsync(ExportListParams? parameters = null, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        await _engine.PageAsync<ExportList, Export>(Exports.ListSpec(parameters, options), cancellationToken, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc cref="Exports.GetAsync"/>
    public async Task<ApiResponse<Export>> GetAsync(string exportId, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        await _engine.JsonAsync<Export>(Exports.GetSpec(exportId, options), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc cref="Exports.GetDownloadLinkAsync"/>
    public async Task<ApiResponse<ExportDownload>> GetDownloadLinkAsync(
        string exportId, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        await _engine.JsonAsync<ExportDownload>(Exports.DownloadLinkSpec(exportId, options), cancellationToken).ConfigureAwait(false);
}
