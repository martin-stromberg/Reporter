// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Net;
using Reporter.Core.Services;

namespace Reporter.Tests;

/// <summary>
/// Contains redaction tests for secure transport failure messages.
/// </summary>
public class FeedTransportHandlerTests_Redaction
{
    /// <summary>
    /// Verifies that secure transport messages contain only scheme, normalized host and port —
    /// never credentials, paths, queries, fragments or tokens.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SecureTransportException_Message_ContainsOnlySchemeAndHostPort()
    {
        using var client = new HttpClient(new FeedTransportHandler(new FakeHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.Found);
            response.Headers.Location = new Uri("http://user:secret@bücher.example:444/private?token=abc#fragment");
            return response;
        })));

        var ex = await Assert.ThrowsAsync<SecureTransportException>(() =>
            client.GetAsync("https://user:secret@bücher.example:444/feed?token=abc#fragment"));

        Assert.Contains("https://xn--bcher-kva.example:444", ex.Message);
        Assert.Contains("http://xn--bcher-kva.example:444", ex.Message);
        Assert.DoesNotContain("secret", ex.Message);
        Assert.DoesNotContain("token", ex.Message);
        Assert.DoesNotContain("feed", ex.Message);
        Assert.DoesNotContain("private", ex.Message);
        Assert.DoesNotContain("fragment", ex.Message);
        Assert.DoesNotContain("bücher", ex.Message);
    }
}
