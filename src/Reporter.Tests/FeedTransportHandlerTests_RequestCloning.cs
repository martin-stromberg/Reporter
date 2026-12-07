// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Net;
using Reporter.Core.Services;

namespace Reporter.Tests;

/// <summary>
/// Contains request cloning and resource handling tests for the <see cref="FeedTransportHandler"/> class.
/// </summary>
public class FeedTransportHandlerTests_RequestCloning
{
    /// <summary>
    /// Verifies that protocol version, version policy and request options survive a redirect.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_RedirectPreservesVersionPolicyAndOptions()
    {
        var seenRequests = new List<HttpRequestMessage>();
        using var client = CreatePipeline(request =>
        {
            seenRequests.Add(request);
            return Task.FromResult(request.RequestUri!.AbsoluteUri == "http://example.com/start"
                ? Redirect("http://example.com/final")
                : new HttpResponseMessage(HttpStatusCode.OK));
        });
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://example.com/start")
        {
            Version = new Version(2, 0),
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        ((IDictionary<string, object?>)request.Options)["TestOption"] = "TestValue";

        using var response = await client.SendAsync(request);

        Assert.Equal(2, seenRequests.Count);
        Assert.All(seenRequests, seen =>
        {
            Assert.Equal(new Version(2, 0), seen.Version);
            Assert.Equal(HttpVersionPolicy.RequestVersionExact, seen.VersionPolicy);
            Assert.Equal("TestValue", ((IDictionary<string, object?>)seen.Options)["TestOption"]);
        });
    }

    /// <summary>
    /// Verifies the redirect method and content rule of one status/method combination.
    /// </summary>
    /// <param name="statusCode">The redirect status code.</param>
    /// <param name="initialMethod">The method of the original request.</param>
    /// <param name="expectedMethod">The expected method of the redirected request.</param>
    /// <param name="expectContent">Whether the redirected request carries the original content.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently, "POST", "GET", false)]
    [InlineData(HttpStatusCode.Found, "POST", "GET", false)]
    [InlineData(HttpStatusCode.SeeOther, "POST", "GET", false)]
    [InlineData(HttpStatusCode.TemporaryRedirect, "POST", "POST", true)]
    [InlineData(HttpStatusCode.PermanentRedirect, "POST", "POST", true)]
    [InlineData(HttpStatusCode.Found, "PUT", "PUT", true)]
    public async Task SendAsync_RedirectAppliesMethodRules(HttpStatusCode statusCode, string initialMethod, string expectedMethod, bool expectContent)
    {
        await AssertRedirectMethodAsync(statusCode, new HttpMethod(initialMethod), new HttpMethod(expectedMethod), expectContent);
    }

    /// <summary>
    /// Verifies that sensitive explicit headers are stripped when the redirect changes origin.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_CrossOriginRedirect_StripsSensitiveHeaders()
    {
        var second = await CaptureSecondRequestHeadersAsync("http://example.com/start", "http://other.example.net/final");

        Assert.False(second.ContainsKey("Authorization"));
        Assert.False(second.ContainsKey("Cookie"));
        Assert.False(second.ContainsKey("Proxy-Authorization"));
        Assert.Equal("yes", second["X-Custom"]);
    }

    /// <summary>
    /// Verifies that sensitive explicit headers survive a same-origin redirect.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_SameOriginRedirect_KeepsSensitiveHeaders()
    {
        var second = await CaptureSecondRequestHeadersAsync("http://example.com/start", "http://example.com/final");

        Assert.Equal("Bearer token", second["Authorization"]);
        Assert.Equal("session=abc", second["Cookie"]);
        Assert.Equal("proxy", second["Proxy-Authorization"]);
    }

    /// <summary>
    /// Verifies that followed intermediate responses are disposed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_IntermediateResponsesDisposed()
    {
        var intermediate = new TrackingResponseMessage(HttpStatusCode.Found);
        intermediate.Headers.Location = new Uri("http://example.com/final");
        var requests = 0;
        using var client = CreatePipeline(_ =>
        {
            requests++;
            return Task.FromResult<HttpResponseMessage>(requests == 1
                ? intermediate
                : new HttpResponseMessage(HttpStatusCode.OK));
        });

        using var response = await client.GetAsync("http://example.com/start");

        Assert.True(intermediate.WasDisposed);
    }

    /// <summary>
    /// Verifies that cancellation propagates out of the redirect chain without conversion.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SendAsync_CancellationToken_PropagatesToEachHop()
    {
        using var cancellation = new CancellationTokenSource();
        using var client = new HttpClient(new FeedTransportHandler(new CancelOnFinalHandler(cancellation)));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetAsync("http://example.com/start", cancellation.Token));
    }

    private static async Task AssertRedirectMethodAsync(HttpStatusCode statusCode, HttpMethod initialMethod, HttpMethod expectedMethod, bool expectContent)
    {
        var methods = new List<HttpMethod>();
        var bodies = new List<string?>();
        using var client = CreatePipeline(async request =>
        {
            methods.Add(request.Method);
            bodies.Add(request.Content is null ? null : await request.Content.ReadAsStringAsync());
            return methods.Count == 1
                ? Redirect("http://example.com/final", statusCode)
                : new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var request = new HttpRequestMessage(initialMethod, "http://example.com/start")
        {
            Content = new StringContent("payload"),
        };

        using var response = await client.SendAsync(request);

        Assert.Equal(2, methods.Count);
        Assert.Equal(expectedMethod, methods[1]);
        Assert.Equal(expectContent ? "payload" : null, bodies[1]);
    }

    private static async Task<Dictionary<string, string>> CaptureSecondRequestHeadersAsync(string startUrl, string targetUrl)
    {
        var requests = new List<HttpRequestMessage>();
        using var client = CreatePipeline(request =>
        {
            requests.Add(request);
            return Task.FromResult(requests.Count == 1
                ? Redirect(targetUrl)
                : new HttpResponseMessage(HttpStatusCode.OK));
        });
        using var request = new HttpRequestMessage(HttpMethod.Get, startUrl);
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer token");
        request.Headers.TryAddWithoutValidation("Cookie", "session=abc");
        request.Headers.TryAddWithoutValidation("Proxy-Authorization", "proxy");
        request.Headers.TryAddWithoutValidation("X-Custom", "yes");

        using var response = await client.SendAsync(request);

        return requests[1].Headers.ToDictionary(
            header => header.Key,
            header => string.Join(",", header.Value),
            StringComparer.OrdinalIgnoreCase);
    }

    private static HttpClient CreatePipeline(Func<HttpRequestMessage, Task<HttpResponseMessage>> responseFactory)
    {
        return new HttpClient(new FeedTransportHandler(new FakeHttpMessageHandler(responseFactory)));
    }

    private static HttpResponseMessage Redirect(string location, HttpStatusCode statusCode = HttpStatusCode.Found)
    {
        var response = new HttpResponseMessage(statusCode);
        response.Headers.Location = new Uri(location, UriKind.RelativeOrAbsolute);
        return response;
    }

    private sealed class TrackingResponseMessage : HttpResponseMessage
    {
        public TrackingResponseMessage(HttpStatusCode statusCode)
            : base(statusCode)
        {
        }

        public bool WasDisposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            WasDisposed = true;
            base.Dispose(disposing);
        }
    }

    private sealed class CancelOnFinalHandler : HttpMessageHandler
    {
        private readonly CancellationTokenSource _cancellation;

        public CancelOnFinalHandler(CancellationTokenSource cancellation)
        {
            _cancellation = cancellation;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (request.RequestUri!.AbsoluteUri == "http://example.com/start")
            {
                return Task.FromResult(Redirect("http://example.com/final"));
            }

            _cancellation.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
