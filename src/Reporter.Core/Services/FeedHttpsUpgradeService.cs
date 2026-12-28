// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.ServiceModel.Syndication;
using System.Xml;
using Reporter.Core.Interfaces;

namespace Reporter.Core.Services;

/// <summary>
/// Probes schema-swapped HTTPS candidates of explicitly entered HTTP feed URLs.
/// </summary>
public class FeedHttpsUpgradeService : IFeedHttpsUpgradeService
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(5);

    private readonly HttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the <see cref="FeedHttpsUpgradeService"/> class.
    /// </summary>
    /// <param name="httpClient">The shared feed transport client.</param>
    public FeedHttpsUpgradeService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public async Task<string?> TryGetHttpsUpgradeUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        if (!TryCreateHttpsCandidate(url, out var candidateUrl, out var candidateUri))
        {
            return null;
        }

        using var probeTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        probeTimeout.CancelAfter(ProbeTimeout);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, candidateUri);
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, probeTimeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var body = await response.Content.ReadAsByteArrayAsync(probeTimeout.Token).ConfigureAwait(false);
            using var stream = new MemoryStream(body, writable: false);
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore };
            using var reader = XmlReader.Create(stream, settings);
            using var feedReader = Atom03NormalizingXmlReader.PrepareFeedReader(reader);
            SyndicationFeed.Load(feedReader);
            return candidateUrl;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static bool TryCreateHttpsCandidate(string url, out string candidateUrl, out Uri candidateUri)
    {
        candidateUrl = string.Empty;
        candidateUri = null!;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var originalUri) ||
            originalUri.Scheme != Uri.UriSchemeHttp)
        {
            return false;
        }

        var schemeSeparatorIndex = url.IndexOf(':');
        if (schemeSeparatorIndex <= 0)
        {
            return false;
        }

        candidateUrl = "https" + url[schemeSeparatorIndex..];
        if (!Uri.TryCreate(candidateUrl, UriKind.Absolute, out candidateUri!) ||
            candidateUri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        return true;
    }
}
