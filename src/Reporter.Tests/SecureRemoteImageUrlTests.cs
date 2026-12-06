// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Reporter.Core.Models;

namespace Reporter.Tests;

/// <summary>
/// Contains tests for the <see cref="SecureRemoteImageUrl"/> native-display guard.
/// </summary>
public class SecureRemoteImageUrlTests
{
    /// <summary>
    /// Verifies that remote HTTP(S) images are never handed to native image controls.
    /// </summary>
    /// <param name="url">The remote URL variant.</param>
    [Theory]
    [InlineData("http://example.com/image.png")]
    [InlineData("https://example.com/image.png")]
    [InlineData("https://example.com:8443/favicon.ico")]
    [InlineData("https://user:secret@example.com/image.png")]
    public void ForDisplay_RemoteHttpUrl_ReturnsNull(string url)
    {
        Assert.Null(SecureRemoteImageUrl.ForDisplay(url));
    }

    /// <summary>
    /// Verifies that other network schemes and network-path references are rejected too.
    /// </summary>
    /// <param name="url">The network image value.</param>
    [Theory]
    [InlineData("ftp://example.com/image.png")]
    [InlineData("//example.com/image.png")]
    public void ForDisplay_OtherNetworkValue_ReturnsNull(string url)
    {
        Assert.Null(SecureRemoteImageUrl.ForDisplay(url));
    }

    /// <summary>
    /// Verifies that local file/app-data, inline data and relative resource values pass through unchanged.
    /// </summary>
    /// <param name="url">The non-network image value.</param>
    [Theory]
    [InlineData("file:///data/user/0/cache/image123.png")]
    [InlineData("ms-appdata:///local/image123.png")]
    [InlineData("ms-appx:///Assets/image.png")]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("cached-image.png")]
    public void ForDisplay_NonNetworkValue_PassesThrough(string url)
    {
        Assert.Equal(url, SecureRemoteImageUrl.ForDisplay(url));
    }

    /// <summary>
    /// Verifies that missing or empty values stay missing so the fallback avatar logic keeps working.
    /// </summary>
    /// <param name="url">The missing image value.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ForDisplay_MissingValue_ReturnsNull(string? url)
    {
        Assert.Null(SecureRemoteImageUrl.ForDisplay(url));
    }

}
