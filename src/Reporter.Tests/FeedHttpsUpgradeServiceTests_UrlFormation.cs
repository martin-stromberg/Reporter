// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Net;
using System.Text;
using Reporter.Core.Services;

namespace Reporter.Tests;

/// <summary>
/// Contains URL formation tests for the <see cref="FeedHttpsUpgradeService"/> class.
/// </summary>
public class FeedHttpsUpgradeServiceTests_UrlFormation
{
    /// <summary>
    /// Verifies that HTTPS and invalid inputs are never probed.
    /// </summary>
    /// <param name="url">The input URL.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("https://example.com/feed")]
    [InlineData("not-a-url")]
    [InlineData("ftp://example.com/feed")]
    public async Task TryGetHttpsUpgradeUrlAsync_HttpsOrInvalidUrl_ReturnsNull(string url)
    {
        var requestCount = 0;
        var service = CreateService(_ =>
        {
            requestCount++;
            return FeedResponse();
        });

        var result = await service.TryGetHttpsUpgradeUrlAsync(url);

        Assert.Null(result);
        Assert.Equal(0, requestCount);
    }

    /// <summary>
    /// Verifies that an implicit HTTP port becomes the implicit HTTPS port.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TryGetHttpsUpgradeUrlAsync_ImplicitPort_UsesHttpsDefaultPort()
    {
        var service = CreateService(_ => FeedResponse());

        var result = await service.TryGetHttpsUpgradeUrlAsync("http://example.com/feed");

        Assert.Equal("https://example.com/feed", result);
    }

    /// <summary>
    /// Verifies that explicit ports and all remaining URL components stay unchanged.
    /// </summary>
    /// <param name="url">The original HTTP URL.</param>
    /// <param name="expectedCandidate">The expected schema-swapped HTTPS candidate.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("http://example.com:8080/feed", "https://example.com:8080/feed")]
    [InlineData("http://example.com:80/feed", "https://example.com:80/feed")]
    [InlineData("http://user:secret@example.com:8080/path/feed.xml?tag=one&token=abc#frag", "https://user:secret@example.com:8080/path/feed.xml?tag=one&token=abc#frag")]
    public async Task TryGetHttpsUpgradeUrlAsync_ExplicitPortOrComponents_PreservedInCandidate(string url, string expectedCandidate)
    {
        var service = CreateService(_ => FeedResponse());

        var result = await service.TryGetHttpsUpgradeUrlAsync(url);

        Assert.Equal(expectedCandidate, result);
    }

    private static FeedHttpsUpgradeService CreateService(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
    {
        return new FeedHttpsUpgradeService(new HttpClient(new FeedTransportHandler(new FakeHttpMessageHandler(responseFactory))));
    }

    private static HttpResponseMessage FeedResponse()
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(TestFeedXml.Rss([], "Probe Feed"), Encoding.UTF8, "application/rss+xml"),
        };
    }
}
