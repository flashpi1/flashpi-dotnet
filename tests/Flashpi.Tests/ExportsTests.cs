using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Flashpi.Models;
using Xunit;

namespace Flashpi.Tests;

public sealed class ExportsTests
{
    private const string ExportId = "019ad8c4-5b20-7e1f-a3c4-2d6e8f0a1b2c";

    private static readonly CreateExport Body = new() { IssuerId = Samples.Id, IssueDateFrom = "2026-11-01", IssueDateTo = "2026-11-30" };

    /// <summary>An export as the API answers it when it is queued: every count but one is null.</summary>
    private static object Queued(string id = ExportId) => new
    {
        id,
        issuerId = Samples.Id,
        environment = "test",
        status = "queued",
        issueDateFrom = "2026-11-01",
        issueDateTo = "2026-11-30",
        documentCount = (int?)null,
        processedCount = 0,
        xmlCount = (int?)null,
        pdfCount = (int?)null,
        sizeBytes = (long?)null,
        failureCode = (string?)null,
        createdAt = "2026-12-02T15:00:00.000Z",
        startedAt = (string?)null,
        completedAt = (string?)null,
        expiresAt = (string?)null,
    };

    private const string Completed = """
        {"id":"019ad8c4-5b20-7e1f-a3c4-2d6e8f0a1b2c","issuerId":"019a1b2c-3d4e-7f60-8a1b-2c3d4e5f6a7b",
         "environment":"live","status":"completed","issueDateFrom":"2026-11-01","issueDateTo":"2026-11-30",
         "documentCount":152,"processedCount":152,"xmlCount":150,"pdfCount":149,"sizeBytes":4821337000,
         "failureCode":null,"createdAt":"2026-12-02T15:00:00.000Z","startedAt":"2026-12-02T15:00:01.000Z",
         "completedAt":"2026-12-02T15:01:30.000Z","expiresAt":"2026-12-09T15:01:30.000Z"}
        """;

    [Fact]
    public async Task Creates_an_export_with_an_idempotency_key_and_reads_it_queued()
    {
        var api = new FakeApi(Reply.Json(Queued(), 202, ("Location", $"/v1/exports/{ExportId}")));
        using var test = new Harness(api);
        var export = await test.Client.Exports.CreateAsync(Body);

        var sent = Assert.Single(api.Requests);
        Assert.Equal("POST", sent.Method);
        Assert.Equal("/v1/exports", sent.Path);
        Assert.Equal("", sent.Query);
        Assert.Equal("application/json", sent.Header("Content-Type"));
        Assert.Equal($"{{\"issuerId\":\"{Samples.Id}\",\"issueDateFrom\":\"2026-11-01\",\"issueDateTo\":\"2026-11-30\"}}", sent.BodyText);
        Assert.True(Guid.TryParse(sent.Header("Idempotency-Key"), out _));

        Assert.Equal(ExportId, export.Id);
        Assert.Equal(Samples.Id, export.IssuerId);
        Assert.Equal(FlashpiEnvironment.Test, export.Environment);
        Assert.Equal(ExportStatus.Queued, export.Status);
        Assert.Equal("2026-11-01", export.IssueDateFrom);
        Assert.Equal("2026-11-30", export.IssueDateTo);
        Assert.Null(export.DocumentCount);
        Assert.Equal(0, export.ProcessedCount);
        Assert.Null(export.XmlCount);
        Assert.Null(export.PdfCount);
        Assert.Null(export.SizeBytes);
        Assert.Null(export.FailureCode);
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 15, 0, 0, TimeSpan.Zero), export.CreatedAt);
        Assert.Null(export.StartedAt);
        Assert.Null(export.CompletedAt);
        Assert.Null(export.ExpiresAt);
    }

    [Fact]
    public async Task Sends_the_same_key_on_a_retry_and_the_callers_key_when_given()
    {
        var api = new FakeApi(Reply.NetworkError(), Reply.Json(Queued(), 202), Reply.Json(Queued(), 202));
        using var test = new Harness(api);
        await test.Client.Exports.CreateAsync(Body);
        Assert.Equal(2, api.Requests.Count);
        Assert.NotNull(api.Requests[0].Header("Idempotency-Key"));
        Assert.Equal(api.Requests[0].Header("Idempotency-Key"), api.Requests[1].Header("Idempotency-Key"));
        Assert.Equal(api.Requests[0].BodyText, api.Requests[1].BodyText);

        var result = await test.Client.Exports.WithResponse.CreateAsync(Body, new RequestOptions { IdempotencyKey = "export-2026-11" });
        Assert.Equal("export-2026-11", api.Last.Header("Idempotency-Key"));
        Assert.Equal(202, result.StatusCode);
        Assert.Equal(Reply.RequestId, result.RequestId);
    }

    [Fact]
    public async Task Reads_a_completed_export_with_a_size_past_the_range_of_an_int()
    {
        var api = new FakeApi(Reply.Json(Completed));
        using var test = new Harness(api);
        var export = await test.Client.Exports.GetAsync(ExportId);

        var sent = Assert.Single(api.Requests);
        Assert.Equal("GET", sent.Method);
        Assert.Equal($"/v1/exports/{ExportId}", sent.Path);
        Assert.Null(sent.Header("Idempotency-Key"));

        Assert.Equal(ExportStatus.Completed, export.Status);
        Assert.Equal(FlashpiEnvironment.Live, export.Environment);
        Assert.Equal(152, export.DocumentCount);
        Assert.Equal(152, export.ProcessedCount);
        Assert.Equal(150, export.XmlCount);
        Assert.Equal(149, export.PdfCount);
        Assert.Equal(4_821_337_000L, export.SizeBytes);
        Assert.Null(export.FailureCode);
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 15, 0, 1, TimeSpan.Zero), export.StartedAt);
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 15, 1, 30, TimeSpan.Zero), export.CompletedAt);
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 15, 1, 30, TimeSpan.Zero), export.ExpiresAt);
    }

    [Fact]
    public async Task Reads_a_failed_export_and_keeps_a_status_this_version_does_not_know()
    {
        var api = new FakeApi(
            Reply.Json("{\"id\":\"x1\",\"status\":\"failed\",\"processedCount\":3,\"failureCode\":\"build_failed\"}"),
            Reply.Json("{\"id\":\"x2\",\"status\":\"archived\",\"processedCount\":0}"));
        using var test = new Harness(api);
        var failed = await test.Client.Exports.GetAsync("x1");
        Assert.Equal(ExportStatus.Failed, failed.Status);
        Assert.Equal("build_failed", failed.FailureCode);
        Assert.Equal(3, failed.ProcessedCount);

        var later = await test.Client.Exports.GetAsync("x2");
        Assert.Equal("archived", later.Status.Value);
        Assert.Equal(new ExportStatus("archived"), later.Status);
        Assert.DoesNotContain(
            later.Status,
            new[] { ExportStatus.Queued, ExportStatus.Processing, ExportStatus.Completed, ExportStatus.Failed, ExportStatus.Expired });
    }

    [Fact]
    public async Task Lists_exports_newest_first_with_their_filters_across_pages()
    {
        var api = new FakeApi(
            Reply.Page([Queued("a"), Queued("b")], "c 2"),
            Reply.Page([Queued("c")]));
        using var test = new Harness(api);
        var ids = new List<string>();
        await foreach (var export in test.Client.Exports.ListAsync(new ExportListParams { Limit = 2, IssuerId = Samples.Id, Status = ExportStatus.Completed }))
        {
            ids.Add(export.Id);
        }
        Assert.Equal(new[] { "a", "b", "c" }, ids);
        Assert.Equal(2, api.Requests.Count);
        Assert.All(api.Requests, sent => Assert.Equal("/v1/exports", sent.Path));
        Assert.Equal($"?limit=2&issuerId={Samples.Id}&status=completed", api.Requests[0].Query);
        Assert.Equal($"?limit=2&issuerId={Samples.Id}&status=completed&cursor=c+2", api.Requests[1].Query);
        Assert.All(api.Requests, sent => Assert.Null(sent.Header("Idempotency-Key")));
    }

    [Fact]
    public async Task Awaits_to_the_first_page_of_exports()
    {
        var api = new FakeApi(Reply.Page([Queued()], "c2"), Reply.Page([]));
        using var test = new Harness(api);
        var page = await test.Client.Exports.ListAsync();
        Assert.Equal(ExportStatus.Queued, Assert.Single(page.Data).Status);
        Assert.True(page.HasNextPage);
        Assert.Equal("", api.Last.Query);
        var result = await test.Client.Exports.WithResponse.ListAsync(new ExportListParams { Status = "queued" });
        Assert.Equal(Reply.RequestId, result.RequestId);
        Assert.Equal("?status=queued", api.Last.Query);
    }

    [Fact]
    public async Task Gets_the_download_link_without_fetching_the_zip()
    {
        var api = new FakeApi(Reply.Json(new
        {
            url = "https://flashpi-exports.s3.us-east-1.amazonaws.com/live/x.zip?X-Amz-Signature=abc",
            expiresAt = "2026-12-02T15:06:30.000Z",
            filename = "flashpi-export-1790012345001-2026-11-01-2026-11-30.zip",
        }));
        using var test = new Harness(api);
        var link = await test.Client.Exports.GetDownloadLinkAsync(ExportId);

        var sent = Assert.Single(api.Requests);
        Assert.Equal("GET", sent.Method);
        Assert.Equal($"/v1/exports/{ExportId}/download", sent.Path);
        Assert.Equal("https://flashpi-exports.s3.us-east-1.amazonaws.com/live/x.zip?X-Amz-Signature=abc", link.Url);
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 15, 6, 30, TimeSpan.Zero), link.ExpiresAt);
        Assert.Equal("flashpi-export-1790012345001-2026-11-01-2026-11-30.zip", link.Filename);
    }

    [Fact]
    public async Task Returns_the_answer_of_the_download_link_with_WithResponse()
    {
        var api = new FakeApi(Reply.Json(new { url = "https://s3.example/x.zip", expiresAt = "2026-12-02T15:06:30.000Z", filename = "x.zip" }));
        using var test = new Harness(api);
        var result = await test.Client.Exports.WithResponse.GetDownloadLinkAsync(ExportId);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal("x.zip", result.Data.Filename);
        var get = new FakeApi(Reply.Json(Queued()));
        using var other = new Harness(get);
        Assert.Equal(ExportId, (await other.Client.Exports.WithResponse.GetAsync(ExportId)).Data.Id);
    }

    [Fact]
    public async Task Throws_the_errors_of_exports_without_retrying_them()
    {
        var api = new FakeApi(
            Reply.Problem(409, "export_in_progress"),
            Reply.Problem(422, "validation_failed", new { errors = new[] { new { field = "issueDateTo", code = "date_too_late", message = "More than a year" } } }),
            Reply.Problem(409, "export_not_ready"),
            Reply.Problem(410, "export_expired"));
        using var test = new Harness(api);

        var inProgress = await Assert.ThrowsAsync<ConflictException>(() => test.Client.Exports.CreateAsync(Body));
        Assert.Equal(ErrorCode.ExportInProgress, inProgress.Code);
        Assert.NotNull(inProgress.IdempotencyKey);
        var invalid = await Assert.ThrowsAsync<UnprocessableEntityException>(() => test.Client.Exports.CreateAsync(Body with { IssueDateTo = "2027-12-01" }));
        Assert.Equal(ErrorCode.ValidationFailed, invalid.Code);
        Assert.Equal("issueDateTo", Assert.Single(invalid.Errors).Field);
        var notReady = await Assert.ThrowsAsync<ConflictException>(() => test.Client.Exports.GetDownloadLinkAsync(ExportId));
        Assert.Equal(ErrorCode.ExportNotReady, notReady.Code);
        var expired = await Assert.ThrowsAsync<ApiException>(() => test.Client.Exports.GetDownloadLinkAsync(ExportId));
        Assert.Equal(410, expired.StatusCode);
        Assert.Equal(ErrorCode.ExportExpired, expired.Code);

        Assert.Equal(4, api.Requests.Count);
    }

    [Fact]
    public async Task Checks_the_arguments_before_sending()
    {
        var api = new FakeApi();
        using var test = new Harness(api);
        await Assert.ThrowsAsync<ArgumentNullException>(() => test.Client.Exports.CreateAsync(null!));
        await Assert.ThrowsAsync<FlashpiException>(() => test.Client.Exports.GetAsync(""));
        await Assert.ThrowsAsync<FlashpiException>(() => test.Client.Exports.GetDownloadLinkAsync(null!));
        Assert.Empty(api.Requests);
    }

    [Fact]
    public async Task Lists_the_export_events_with_their_export()
    {
        var api = new FakeApi(Reply.Json($$$"""
            {"data":[
              {"id":"e1","type":"export.completed","environment":"live","createdAt":"2026-12-02T15:01:30.000Z","data":{{{Completed}}}},
              {"id":"e2","type":"export.failed","environment":"test","createdAt":"2026-12-02T15:01:30.000Z",
               "data":{"id":"x1","status":"failed","processedCount":3,"failureCode":"build_failed"}}],
             "pagination":{"nextCursor":null,"hasMore":false}}
            """));
        using var test = new Harness(api);
        var events = new List<Event>();
        await foreach (var item in test.Client.Events.ListAsync(new EventListParams { Type = EventType.ExportCompleted }))
        {
            events.Add(item);
        }
        Assert.Equal("?type=export.completed", api.Last.Query);
        var completed = Assert.IsType<ExportEvent>(events[0]);
        Assert.Equal(EventType.ExportCompleted, completed.Type);
        Assert.Equal(ExportStatus.Completed, completed.Data.Status);
        Assert.Equal(4_821_337_000L, completed.Data.SizeBytes);
        var failed = Assert.IsType<ExportEvent>(events[1]);
        Assert.Equal(EventType.ExportFailed, failed.Type);
        Assert.Equal("build_failed", failed.Data.FailureCode);
        Assert.Equal(new[] { "e1", "e2" }, events.Select(item => item.Id));
    }
}
