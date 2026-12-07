// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Net;
using System.Text;
using Reporter.Core.Services;

namespace Reporter.Tests;

/// <summary>
/// Contains secure transport propagation tests for the <see cref="FeedSearchService"/> class.
/// </summary>
public class FeedSearchServiceTests_SecureTransport
{
    /// <summary>
    /// Verifies that a downgrade during autodiscovery is not swallowed as source unavailability.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SearchAsync_DowngradeRedirect_SurfacesSecureTransportError()
    {
        var service = CreateService(request =>
        {
            if (request.RequestUri!.Host == "directory.test")
            {
                return JsonArrayResponse();
            }

            return Redirect("http://example.com/feed");
        });

        var ex = await Assert.ThrowsAsync<SecureTransportException>(() => service.SearchAsync("https://example.com"));

        Assert.Equal(SecureTransportReason.Downgrade, ex.Reason);
    }

    /// <summary>
    /// Verifies that a downgrade in a standard feed path probe aborts probing as a security finding.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SearchAsync_DowngradeInStandardPathProbe_SurfacesSecureTransportError()
    {
        var service = CreateService(request =>
        {
            if (request.RequestUri!.Host == "directory.test")
            {
                return JsonArrayResponse();
            }

            if (request.RequestUri.AbsolutePath == "/")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("<html><head></head><body>site</body></html>", Encoding.UTF8, "text/html"),
                };
            }

            return Redirect("http://example.com/feed");
        });

        var ex = await Assert.ThrowsAsync<SecureTransportException>(() => service.SearchAsync("https://example.com"));

        Assert.Equal(SecureTransportReason.Downgrade, ex.Reason);
    }

    private static FeedSearchService CreateService(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
    {
        var client = new HttpClient(new FeedTransportHandler(new FakeHttpMessageHandler(responseFactory)));
        return new FeedSearchService(client, "http://directory.test/search");
    }

    private static HttpResponseMessage JsonArrayResponse()
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("[]", Encoding.UTF8, "application/json"),
        };
    }

    private static HttpResponseMessage Redirect(string location)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = new Uri(location);
        return response;
    }
}
