using System;
using System.Linq;
using System.Threading.Tasks;
using Flashpi.Models;
using Xunit;

namespace Flashpi.Tests;

public sealed class CertificateDeletionTests
{
    private static object Deleted(string id = Samples.OtherId) => new
    {
        id,
        issuerId = Samples.Id,
        environment = "live",
        allModes = true,
        status = "deleted",
        usable = false,
        subject = "CN=MARIA PEREZ",
        issuedBy = "CN=AUTORIDAD",
        serialNumber = "4f2a9c01",
        validFrom = "2026-01-01T00:00:00.000Z",
        validUntil = "2028-01-01T00:00:00.000Z",
        sha256Fingerprint = "ab",
        ruc = "1790000000001",
        revocation = (object?)null,
        rejection = (object?)null,
        warnings = Array.Empty<object>(),
        deletedAt = "2026-12-02T15:04:05.000Z",
        createdAt = "2026-11-01T12:00:00.000Z",
        updatedAt = "2026-12-02T15:04:05.000Z",
    };

    [Fact]
    public async Task Deletes_a_certificate_and_returns_it_deleted()
    {
        var api = new FakeApi(Reply.Json(Deleted()));
        using var test = new Harness(api);
        var certificate = await test.Client.Issuers.Certificates.DeleteAsync(Samples.Id, Samples.OtherId);
        Assert.Equal(Samples.OtherId, certificate.Id);
        Assert.Equal(CertificateStatus.Deleted, certificate.Status);
        Assert.False(certificate.Usable);
        Assert.True(certificate.AllModes);
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 15, 4, 5, TimeSpan.Zero), certificate.DeletedAt);
        Assert.Equal("4f2a9c01", certificate.SerialNumber);
        Assert.Null(certificate.Revocation);

        var sent = Assert.Single(api.Requests);
        Assert.Equal("DELETE", sent.Method);
        Assert.Equal($"/v1/issuers/{Samples.Id}/certificates/{Samples.OtherId}", sent.Path);
        Assert.Null(sent.Body);
        Assert.Null(sent.Header("Idempotency-Key"));
    }

    [Fact]
    public async Task Returns_the_answer_of_a_deletion_with_WithResponse()
    {
        var api = new FakeApi(Reply.Json(Deleted()));
        using var test = new Harness(api);
        var result = await test.Client.Issuers.Certificates.WithResponse.DeleteAsync(Samples.Id, Samples.OtherId);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal(Reply.RequestId, result.RequestId);
        Assert.Equal(CertificateStatus.Deleted, result.Data.Status);
    }

    [Fact]
    public async Task Refuses_a_certificate_in_use_without_retrying()
    {
        var api = new FakeApi(Reply.Problem(409, "certificate_in_use"));
        using var test = new Harness(api);
        var error = await Assert.ThrowsAsync<ConflictException>(() => test.Client.Issuers.Certificates.DeleteAsync(Samples.Id, Samples.OtherId));
        Assert.Equal(ErrorCode.CertificateInUse, error.Code);
        Assert.Single(api.Requests);
    }

    [Fact]
    public async Task Needs_a_live_key_for_a_certificate_of_both_modes_once_the_issuer_has_live_documents()
    {
        var api = new FakeApi(Reply.Problem(403, "live_key_required"));
        using var test = new Harness(api);
        var error = await Assert.ThrowsAsync<PermissionDeniedException>(() => test.Client.Issuers.Certificates.DeleteAsync(Samples.Id, Samples.OtherId));
        Assert.Equal(ErrorCode.LiveKeyRequired, error.Code);
        Assert.Single(api.Requests);
    }

    [Fact]
    public async Task Deletes_it_again_while_the_p12_could_not_be_erased_yet()
    {
        var api = new FakeApi(Reply.Problem(503, "service_unavailable"), Reply.Json(Deleted()));
        using var test = new Harness(api);
        var certificate = await test.Client.Issuers.Certificates.DeleteAsync(Samples.Id, Samples.OtherId);
        Assert.Equal(CertificateStatus.Deleted, certificate.Status);
        Assert.Equal(new[] { "DELETE", "DELETE" }, api.Requests.Select(sent => sent.Method));
    }

    [Fact]
    public async Task Throws_the_unfinished_deletion_once_the_retries_run_out()
    {
        var api = new FakeApi(Reply.Problem(503, "service_unavailable"));
        using var test = new Harness(api, options => { options.MaxRetries = 0; return options; });
        var error = await Assert.ThrowsAsync<InternalServerException>(() => test.Client.Issuers.Certificates.DeleteAsync(Samples.Id, Samples.OtherId));
        Assert.Equal(503, error.StatusCode);
        Assert.Equal(ErrorCode.ServiceUnavailable, error.Code);
    }

    [Fact]
    public async Task Returns_the_certificate_when_a_retry_finds_it_deleted_already()
    {
        // Deleting a deleted certificate changes nothing: the retry gets it again.
        var api = new FakeApi(Reply.NetworkError(), Reply.Json(Deleted()));
        using var test = new Harness(api);
        var certificate = await test.Client.Issuers.Certificates.DeleteAsync(Samples.Id, Samples.OtherId);
        Assert.Equal(CertificateStatus.Deleted, certificate.Status);
        Assert.Equal(2, api.Requests.Count);
    }

    [Fact]
    public async Task Throws_a_404_on_a_retried_deletion_since_a_deleted_certificate_stays()
    {
        var api = new FakeApi(Reply.NetworkError(), Reply.Problem(404, "not_found"));
        using var test = new Harness(api);
        var error = await Assert.ThrowsAsync<NotFoundException>(() => test.Client.Issuers.Certificates.DeleteAsync(Samples.Id, Samples.OtherId));
        Assert.Equal(ErrorCode.NotFound, error.Code);
        Assert.Equal(2, api.Requests.Count);
    }

    [Fact]
    public async Task Checks_both_ids_before_sending()
    {
        var api = new FakeApi();
        using var test = new Harness(api);
        await Assert.ThrowsAsync<FlashpiException>(() => test.Client.Issuers.Certificates.DeleteAsync(Samples.Id, " "));
        await Assert.ThrowsAsync<FlashpiException>(() => test.Client.Issuers.Certificates.DeleteAsync(null!, Samples.OtherId));
        Assert.Empty(api.Requests);
    }
}
