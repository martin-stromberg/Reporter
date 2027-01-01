// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Reporter.Core.Services;

namespace Reporter.Tests;

/// <summary>
/// Contains tests for the shared <see cref="HttpsUpgradeUrlResolver"/> decision flow.
/// </summary>
public class HttpsUpgradeUrlResolverTests
{
    /// <summary>
    /// Verifies that an externally cancelled confirmation is propagated rather
    /// than interpreted as a rejection that keeps the original HTTP URL.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ResolveConfirmedUrlAsync_ExternallyCancelledConfirm_PropagatesCancellation()
    {
        var upgradeService = new FakeFeedHttpsUpgradeService
        {
            NextResult = "https://example.com/feed",
        };
        var resolver = new HttpsUpgradeUrlResolver(upgradeService);
        using var cancellation = new CancellationTokenSource();

        await Assert.ThrowsAsync<OperationCanceledException>(() => resolver.ResolveConfirmedUrlAsync(
            "http://example.com/feed",
            isOnline: true,
            confirmAsync: (_, _) =>
            {
                cancellation.Cancel();
                throw new OperationCanceledException(cancellation.Token);
            },
            cancellation.Token));
    }

    /// <summary>
    /// Verifies that a confirmation failure unrelated to external cancellation
    /// keeps the conservative original-URL behavior.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ResolveConfirmedUrlAsync_NonCancellingConfirmFailure_KeepsOriginalUrl()
    {
        var upgradeService = new FakeFeedHttpsUpgradeService
        {
            NextResult = "https://example.com/feed",
        };
        var resolver = new HttpsUpgradeUrlResolver(upgradeService);

        var result = await resolver.ResolveConfirmedUrlAsync(
            "http://example.com/feed",
            isOnline: true,
            confirmAsync: (_, _) => throw new InvalidOperationException("dialog failed"));

        Assert.Equal("http://example.com/feed", result);
    }
}
