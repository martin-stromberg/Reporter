// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Net;
using System.Text;
using Reporter.Core.Services;

namespace Reporter.Tests;

/// <summary>
/// Contains probe outcome tests for the <see cref="FeedHttpsUpgradeService"/> class.
/// </summary>
public class FeedHttpsUpgradeServiceTests_ProbeResults
{
    /// <summary>
    /// Verifies that a parseable feed response returns the schema-swapped original URL,
    /// even when the probe itself was redirected elsewhere.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TryGetHttpsUpgradeUrlAsync_FeedResponse_ReturnsSchemaSwappedOriginal()
    {
        var initialRequestCount = 0;
        var service = CreateService(request =>
        {
            if (request.RequestUri!.AbsoluteUri == "https://example.com/feed")
            {
                initialRequestCount++;
                var redirect = new HttpResponseMessage(HttpStatusCode.Found);
                redirect.Headers.Location = new Uri("https://cdn.example.net/feed");
                return redirect;
            }

            return FeedResponse(TestFeedXml.Rss([], "Probe Feed"));
        });

        var result = await service.TryGetHttpsUpgradeUrlAsync("http://example.com/feed");

        Assert.Equal("https://example.com/feed", result);
        Assert.Equal(1, initialRequestCount);
    }

    /// <summary>
    /// Verifies that an Atom 0.3 document counts as a parseable feed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TryGetHttpsUpgradeUrlAsync_Atom03Feed_ReturnsCandidate()
    {
        var service = CreateService(_ => FeedResponse(TestFeedXml.Atom03([], "Probe Feed")));

        var result = await service.TryGetHttpsUpgradeUrlAsync("http://example.com/feed");

        Assert.Equal("https://example.com/feed", result);
    }

    /// <summary>
    /// Verifies that non-success statuses, non-feed documents and parse errors are negative probes.
    /// </summary>
    /// <param name="statusCode">The HTTP status code to return.</param>
    /// <param name="body">The response body.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(HttpStatusCode.NotFound, "<html>not found</html>")]
    [InlineData(HttpStatusCode.InternalServerError, "<html>error</html>")]
    [InlineData(HttpStatusCode.OK, "<html><body>website</body></html>")]
    [InlineData(HttpStatusCode.OK, "<notes><note>not a feed</note></notes>")]
    [InlineData(HttpStatusCode.OK, "<rss><channel>")]
    public async Task TryGetHttpsUpgradeUrlAsync_Non2xxOrNonFeed_ReturnsNull(HttpStatusCode statusCode, string body)
    {
        var service = CreateService(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8),
        });

        var result = await service.TryGetHttpsUpgradeUrlAsync("http://example.com/feed");

        Assert.Null(result);
    }

    /// <summary>
    /// Verifies that transport, TLS-like and secure downgrade probe failures are isolated as negative results.
    /// </summary>
    /// <param name="exceptionKind">The exception kind to throw.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("network")]
    [InlineData("downgrade")]
    [InlineData("overflow")]
    public async Task TryGetHttpsUpgradeUrlAsync_TlsNetworkTimeoutOrDowngrade_ReturnsNull(string exceptionKind)
    {
        var service = CreateService(_ =>
        {
            throw exceptionKind switch
            {
                "downgrade" => new SecureTransportException(SecureTransportReason.Downgrade, "downgrade"),
                "overflow" => new SecureTransportException(SecureTransportReason.RedirectOverflow, "overflow"),
                _ => new HttpRequestException("TLS validation failed"),
            };
        });

        var result = await service.TryGetHttpsUpgradeUrlAsync("http://example.com/feed");

        Assert.Null(result);
    }

    /// <summary>
    /// Verifies that the five-second probe timeout also covers a slow response body.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TryGetHttpsUpgradeUrlAsync_SlowBody_TimesOutAndReturnsNull()
    {
        var service = CreateService(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new BlockingReadStream()),
        });

        var result = await service.TryGetHttpsUpgradeUrlAsync("http://example.com/feed");

        Assert.Null(result);
    }

    /// <summary>
    /// Verifies that caller cancellation is propagated instead of being interpreted as a negative probe.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TryGetHttpsUpgradeUrlAsync_ExternalCancellation_Propagates()
    {
        var service = CreateService(_ => FeedResponse(TestFeedXml.Rss([], "Probe Feed")));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.TryGetHttpsUpgradeUrlAsync("http://example.com/feed", cancellation.Token));
    }

    private static FeedHttpsUpgradeService CreateService(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
    {
        return new FeedHttpsUpgradeService(new HttpClient(new FeedTransportHandler(new FakeHttpMessageHandler(responseFactory))));
    }

    private static HttpResponseMessage FeedResponse(string xml)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(xml, Encoding.UTF8, "application/rss+xml"),
        };
    }

    private sealed class BlockingReadStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }
    }
}
