// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Net;
using Reporter.Core.Services;

namespace Reporter.Tests;

/// <summary>
/// Contains redirect matrix tests for the <see cref="FeedTransportHandler"/> class.
/// </summary>
public class FeedTransportHandlerTests_Redirects
{
    /// <summary>
    /// Verifies that a same-host HTTP-to-HTTP redirect is followed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_HttpToHttpRedirectSameHost_Follows()
    {
        await AssertFollowsAsync("http://example.com/start", "http://example.com/final");
    }

    /// <summary>
    /// Verifies that a cross-host HTTP-to-HTTP redirect is followed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_HttpToHttpRedirectCrossHost_Follows()
    {
        await AssertFollowsAsync("http://example.com/start", "http://cdn.example.net/final");
    }

    /// <summary>
    /// Verifies that a same-host HTTP-to-HTTPS redirect is followed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_HttpToHttpsRedirectSameHost_Follows()
    {
        await AssertFollowsAsync("http://example.com/start", "https://example.com/final");
    }

    /// <summary>
    /// Verifies that a cross-host HTTP-to-HTTPS redirect is followed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_HttpToHttpsRedirectCrossHost_Follows()
    {
        await AssertFollowsAsync("http://example.com/start", "https://cdn.example.net/final");
    }

    /// <summary>
    /// Verifies that HTTPS-to-HTTPS redirects are followed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_HttpsToHttpsRedirect_Follows()
    {
        await AssertFollowsAsync("https://example.com/start", "https://cdn.example.net/final");
    }

    /// <summary>
    /// Verifies that a same-host HTTPS-to-HTTP redirect is refused.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_HttpsToHttpRedirectSameHost_ThrowsSecureTransport()
    {
        await AssertDowngradeAsync("https://example.com/start", "http://example.com/final");
    }

    /// <summary>
    /// Verifies that a cross-host HTTPS-to-HTTP redirect is refused.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_HttpsToHttpRedirectCrossHost_ThrowsSecureTransport()
    {
        await AssertDowngradeAsync("https://example.com/start", "http://other.example.net/final");
    }

    /// <summary>
    /// Verifies that a redirect back to HTTP after an HTTPS upgrade in the same chain is a downgrade.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_UpgradeThenDowngradeInChain_Throws()
    {
        using var client = CreatePipeline(request =>
        {
            return request.RequestUri!.AbsoluteUri switch
            {
                "http://example.com/start" => Redirect("https://example.com/secure"),
                "https://example.com/secure" => Redirect("http://example.com/plain"),
                _ => new HttpResponseMessage(HttpStatusCode.OK),
            };
        });

        var ex = await Assert.ThrowsAsync<SecureTransportException>(() => client.GetAsync("http://example.com/start"));

        Assert.Equal(SecureTransportReason.Downgrade, ex.Reason);
    }

    /// <summary>
    /// Verifies that at most five redirect hops are followed and the sixth follow-up is never sent.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_MoreThan5Hops_ThrowsRedirectOverflow()
    {
        var requestCount = 0;
        using var client = CreatePipeline(_ =>
        {
            requestCount++;
            return Redirect("http://example.com/loop");
        });

        var ex = await Assert.ThrowsAsync<SecureTransportException>(() => client.GetAsync("http://example.com/loop"));

        Assert.Equal(SecureTransportReason.RedirectOverflow, ex.Reason);
        Assert.Equal(1 + FeedTransportHandler.MaxRedirectHops, requestCount);
    }

    /// <summary>
    /// Verifies that a non-HTTP redirect target is not followed and remains the final response.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_NonHttpRedirectTarget_NotFollowed()
    {
        var requestCount = 0;
        using var client = CreatePipeline(_ =>
        {
            requestCount++;
            return Redirect("file:///etc/passwd");
        });

        using var response = await client.GetAsync("http://example.com/start");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal(1, requestCount);
    }

    private static async Task AssertFollowsAsync(string startUrl, string finalUrl)
    {
        using var client = CreatePipeline(request =>
        {
            return request.RequestUri!.AbsoluteUri == startUrl
                ? Redirect(finalUrl)
                : new HttpResponseMessage(HttpStatusCode.OK);
        });

        using var response = await client.GetAsync(startUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(finalUrl, response.RequestMessage?.RequestUri?.AbsoluteUri);
    }

    private static async Task AssertDowngradeAsync(string startUrl, string targetUrl)
    {
        using var client = CreatePipeline(_ => Redirect(targetUrl));

        var ex = await Assert.ThrowsAsync<SecureTransportException>(() => client.GetAsync(startUrl));

        Assert.Equal(SecureTransportReason.Downgrade, ex.Reason);
    }

    private static HttpClient CreatePipeline(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
    {
        return new HttpClient(new FeedTransportHandler(new FakeHttpMessageHandler(responseFactory)));
    }

    private static HttpResponseMessage Redirect(string location)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = new Uri(location, UriKind.RelativeOrAbsolute);
        return response;
    }
}
