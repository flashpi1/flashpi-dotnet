using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Flashpi.Models;
using Xunit;

namespace Flashpi.Tests;

public sealed class CertificateUploadLinksTests
{
    private const string LinkId = "019b7c1e-2a30-7d4f-9b52-6c7d8e9fa0b1";
    private const string Url = "https://flashpi.com.ec/app/certificate-upload#token=t0k3n";

    private static object Link(string status = "active", string? url = null, string? certificateId = null, object? authorization = null) => new
    {
        id = LinkId,
        issuerId = Samples.Id,
        environment = "live",
        status,
        url,
        attemptsLeft = 10,
        certificateId,
        authorization,
        expiresAt = "2027-01-06T15:00:00.000Z",
        usedAt = (string?)null,
        revokedAt = status == "revoked" ? "2026-12-30T16:00:00.000Z" : null,
        createdAt = "2026-12-30T15:00:00.000Z",
    };

    [Fact]
    public async Task Creates_a_link_with_its_url()
    {
        var api = new FakeApi(Reply.Json(Link(url: Url), 201));
        using var test = new Harness(api);
        var link = await test.Client.Issuers.CertificateUploadLinks.CreateAsync(Samples.Id);
        Assert.Equal(LinkId, link.Id);
        Assert.Equal(Samples.Id, link.IssuerId);
        Assert.Equal(FlashpiEnvironment.Live, link.Environment);
        Assert.Equal(CertificateUploadLinkStatus.Active, link.Status);
        Assert.Equal(Url, link.Url);
        Assert.Equal(10, link.AttemptsLeft);
        Assert.Null(link.CertificateId);
        Assert.Null(link.Authorization);
        Assert.Equal(new DateTimeOffset(2027, 1, 6, 15, 0, 0, TimeSpan.Zero), link.ExpiresAt);

        var sent = Assert.Single(api.Requests);
        Assert.Equal("POST", sent.Method);
        Assert.Equal($"/v1/issuers/{Samples.Id}/certificate-upload-links", sent.Path);
        Assert.True(sent.Body is null || sent.Body.Length == 0);
        Assert.True(Guid.TryParse(sent.Header("Idempotency-Key"), out _));
    }

    [Fact]
    public async Task Has_no_url_when_the_first_response_was_lost_and_the_SDK_retried()
    {
        // The API does not keep the url, so the answer it repeats for the same key has none.
        var api = new FakeApi(Reply.NetworkError(), Reply.Json(Link(), 201));
        using var test = new Harness(api);
        var link = await test.Client.Issuers.CertificateUploadLinks.CreateAsync(Samples.Id);
        Assert.Null(link.Url);
        Assert.Equal(CertificateUploadLinkStatus.Active, link.Status);
        Assert.Equal(2, api.Requests.Count);
        Assert.NotNull(api.Requests[0].Header("Idempotency-Key"));
        Assert.Equal(api.Requests[0].Header("Idempotency-Key"), api.Requests[1].Header("Idempotency-Key"));
    }

    [Fact]
    public async Task Lists_the_links_of_every_page()
    {
        var api = new FakeApi(Reply.Page([Link()], "cursor-2"), Reply.Page([Link("attempts_exhausted")]));
        using var test = new Harness(api);
        var statuses = new List<CertificateUploadLinkStatus>();
        await foreach (var link in test.Client.Issuers.CertificateUploadLinks.ListAsync(Samples.Id, new CertificateUploadLinkListParams { Limit = 1 }))
        {
            Assert.Null(link.Url);
            statuses.Add(link.Status);
        }
        Assert.Equal(new[] { CertificateUploadLinkStatus.Active, CertificateUploadLinkStatus.AttemptsExhausted }, statuses);
        Assert.Equal(new[] { "?limit=1", "?limit=1&cursor=cursor-2" }, api.Requests.Select(sent => sent.Query));
        Assert.All(api.Requests, sent => Assert.Equal($"/v1/issuers/{Samples.Id}/certificate-upload-links", sent.Path));
    }

    [Fact]
    public async Task Reads_the_authorization_the_holder_accepted()
    {
        var authorization = new
        {
            acceptedAt = "2026-12-31T10:00:00.000Z",
            version = "2026-12-30",
            text = "Autorizo a Ofertas S.A. a guardar esta firma.",
            ipAddress = "203.0.113.7",
        };
        var api = new FakeApi(Reply.Json(Link("used", certificateId: Samples.OtherId, authorization: authorization)));
        using var test = new Harness(api);
        var link = await test.Client.Issuers.CertificateUploadLinks.GetAsync(Samples.Id, LinkId);
        Assert.Equal(CertificateUploadLinkStatus.Used, link.Status);
        Assert.Equal(Samples.OtherId, link.CertificateId);
        Assert.Equal(
            new CertificateUploadAuthorization
            {
                AcceptedAt = new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero),
                Version = "2026-12-30",
                Text = "Autorizo a Ofertas S.A. a guardar esta firma.",
                IpAddress = "203.0.113.7",
            },
            link.Authorization);

        var sent = Assert.Single(api.Requests);
        Assert.Equal("GET", sent.Method);
        Assert.Equal($"/v1/issuers/{Samples.Id}/certificate-upload-links/{LinkId}", sent.Path);
    }

    [Fact]
    public async Task Revokes_a_link_and_returns_it()
    {
        var api = new FakeApi(Reply.Json(Link("revoked")));
        using var test = new Harness(api);
        var result = await test.Client.Issuers.CertificateUploadLinks.WithResponse.RevokeAsync(Samples.Id, LinkId);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal(Reply.RequestId, result.RequestId);
        Assert.Equal(CertificateUploadLinkStatus.Revoked, result.Data.Status);
        Assert.Equal(new DateTimeOffset(2026, 12, 30, 16, 0, 0, TimeSpan.Zero), result.Data.RevokedAt);

        var sent = Assert.Single(api.Requests);
        Assert.Equal("DELETE", sent.Method);
        Assert.Equal($"/v1/issuers/{Samples.Id}/certificate-upload-links/{LinkId}", sent.Path);
        Assert.Null(sent.Body);
        Assert.Null(sent.Header("Idempotency-Key"));
    }

    [Fact]
    public async Task Throws_a_404_on_a_retried_revocation_since_a_revoked_link_stays()
    {
        var api = new FakeApi(Reply.NetworkError(), Reply.Problem(404, "not_found"));
        using var test = new Harness(api);
        var error = await Assert.ThrowsAsync<NotFoundException>(() => test.Client.Issuers.CertificateUploadLinks.RevokeAsync(Samples.Id, LinkId));
        Assert.Equal(ErrorCode.NotFound, error.Code);
        Assert.Equal(2, api.Requests.Count);
    }

    [Fact]
    public async Task Checks_the_ids_before_sending()
    {
        var api = new FakeApi();
        using var test = new Harness(api);
        var links = test.Client.Issuers.CertificateUploadLinks;
        await Assert.ThrowsAsync<FlashpiException>(() => links.CreateAsync(" "));
        await Assert.ThrowsAsync<FlashpiException>(() => links.GetAsync(Samples.Id, ""));
        await Assert.ThrowsAsync<FlashpiException>(() => links.RevokeAsync(null!, LinkId));
        Assert.Throws<FlashpiException>(() => links.ListAsync(".."));
        Assert.Empty(api.Requests);
    }
}
