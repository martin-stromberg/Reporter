// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Reporter.Core.Interfaces;

namespace Reporter.Tests;

/// <summary>
/// A configurable fake of the HTTPS upgrade probe for view model tests.
/// </summary>
public sealed class FakeFeedHttpsUpgradeService : IFeedHttpsUpgradeService
{
    /// <summary>
    /// Gets or sets the probe result returned for the next and subsequent calls.
    /// </summary>
    public string? NextResult { get; set; }

    /// <summary>
    /// Gets or sets the exception thrown by the probe.
    /// </summary>
    public Exception? NextException { get; set; }

    /// <summary>
    /// Gets or sets an optional custom probe implementation; when set it takes
    /// precedence over <see cref="NextResult"/> and <see cref="NextException"/>,
    /// e.g. to gate the probe completion behind a manual signal.
    /// </summary>
    public Func<CancellationToken, Task<string?>>? ProbeHandler { get; set; }

    /// <summary>
    /// Gets the URLs passed to the probe.
    /// </summary>
    public List<string> RequestedUrls { get; } = [];

    /// <inheritdoc />
    public Task<string?> TryGetHttpsUpgradeUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        RequestedUrls.Add(url);
        if (ProbeHandler is not null)
        {
            return ProbeHandler(cancellationToken);
        }

        if (NextException is not null)
        {
            return Task.FromException<string?>(NextException);
        }

        return Task.FromResult(NextResult);
    }
}
