// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Diagnostics;
using Reporter.Core.Interfaces;

using ConfirmHttpsUpgradeAsync = System.Func<string, string, System.Threading.Tasks.Task<bool>>;

namespace Reporter.Core.Services;

/// <summary>
/// Shared HTTPS upgrade decision for the add and edit flows: probes the
/// schema-swapped HTTPS candidate of an explicit HTTP URL once and uses it
/// only after the visible user confirmation. Probe or dialog failures
/// conservatively keep the original URL; an externally cancelled operation
/// propagates the cancellation instead of being read as a negative probe.
/// </summary>
public class HttpsUpgradeUrlResolver
{
    private readonly IFeedHttpsUpgradeService _upgradeService;

    /// <summary>
    /// Initializes a new instance of the <see cref="HttpsUpgradeUrlResolver"/> class.
    /// </summary>
    /// <param name="upgradeService">The probe service for schema-swapped HTTPS candidates.</param>
    public HttpsUpgradeUrlResolver(IFeedHttpsUpgradeService upgradeService)
    {
        _upgradeService = upgradeService;
    }

    /// <summary>
    /// Resolves the URL to persist: only an explicit HTTP URL is probed online,
    /// and the schema-swapped candidate is used solely after the visible user
    /// confirmation. Any probe or dialog failure conservatively keeps the
    /// original URL.
    /// </summary>
    /// <param name="url">The URL entered or confirmed by the user.</param>
    /// <param name="isOnline">Whether the device is currently online; offline there is no probe.</param>
    /// <param name="confirmAsync">The UI confirmation callback, or <see langword="null"/> to never upgrade.</param>
    /// <param name="cancellationToken">Cancels the operation; the cancellation propagates to the caller.</param>
    /// <returns>A task that represents the asynchronous operation. The task result is the URL to persist.</returns>
    public async Task<string> ResolveConfirmedUrlAsync(
        string url,
        bool isOnline,
        ConfirmHttpsUpgradeAsync? confirmAsync,
        CancellationToken cancellationToken = default)
    {
        if (!isOnline ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttp)
        {
            return url;
        }

        string? candidateUrl;
        try
        {
            candidateUrl = await _upgradeService.TryGetHttpsUpgradeUrlAsync(url, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // An externally cancelled operation is aborted, not read as a negative probe.
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"HTTPS upgrade probe failed: {ex}");
            return url;
        }

        if (candidateUrl is null || confirmAsync is null)
        {
            return url;
        }

        // The sheet may have been closed while the probe was in flight — the
        // confirmation dialog must not appear for an abandoned operation.
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return await confirmAsync(url, candidateUrl) ? candidateUrl : url;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A cancelled sheet/dialog aborts the user action; it is not a
            // rejection that would persist the original HTTP URL.
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"ConfirmHttpsUpgradeAsync failed: {ex}");
            return url;
        }
    }
}
