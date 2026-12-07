// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

namespace Reporter.Core.Interfaces;

/// <summary>
/// Probes whether an explicitly entered unencrypted feed URL is available as a parseable feed over HTTPS.
/// </summary>
public interface IFeedHttpsUpgradeService
{
    /// <summary>
    /// Probes the schema-swapped HTTPS candidate of an explicit HTTP feed URL.
    /// </summary>
    /// <param name="url">The original feed URL entered by the user.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result is the schema-swapped
    /// HTTPS candidate when it returns a success status and a parseable feed; otherwise <see langword="null"/>.
    /// </returns>
    Task<string?> TryGetHttpsUpgradeUrlAsync(string url, CancellationToken cancellationToken = default);
}
