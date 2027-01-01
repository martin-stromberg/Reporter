// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Reporter.Core.Models;

namespace Reporter.Tests;

/// <summary>
/// Contains transport derivation tests for the <see cref="FeedListItem"/> class.
/// </summary>
public class FeedListItemTests_Transport
{
    /// <summary>
    /// Verifies that the insecure transport marker is derived only from the stored URL scheme.
    /// </summary>
    /// <param name="url">The stored feed URL.</param>
    /// <param name="expected">The expected marker value.</param>
    [Theory]
    [InlineData("http://example.com/feed", true)]
    [InlineData("HTTP://example.com/feed", true)]
    [InlineData("https://example.com/feed", false)]
    public void FeedListItem_IsInsecureTransport_DerivesFromUrlScheme(string url, bool expected)
    {
        var item = new FeedListItem
        {
            Id = Guid.NewGuid(),
            Title = "Feed",
            Url = url,
            UnreadCount = 0,
            NotificationsEnabled = true,
        };

        Assert.Equal(expected, item.IsInsecureTransport);
    }
}
