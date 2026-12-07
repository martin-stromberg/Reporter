// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Net;

namespace Reporter.Core.Services;

/// <summary>
/// Applies the feed transport redirect rules explicitly and consistently on all platforms.
/// </summary>
public class FeedTransportHandler : DelegatingHandler
{
    // Preliminary security limit owned by issue #227: when central resource
    // limits are introduced there, this constant is adopted or replaced without
    // changing its value.
    /// <summary>
    /// The maximum number of redirect hops followed after the initial request.
    /// </summary>
    public const int MaxRedirectHops = 5;

    private static readonly string[] SensitiveHeaderNames =
    [
        "Authorization",
        "Cookie",
        "Proxy-Authorization",
    ];

    /// <summary>
    /// Initializes a new instance of the <see cref="FeedTransportHandler"/> class.
    /// </summary>
    /// <param name="innerHandler">The inner handler with automatic redirects disabled.</param>
    public FeedTransportHandler(HttpMessageHandler innerHandler)
        : base(innerHandler)
    {
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri is null)
        {
            throw new InvalidOperationException("The feed request requires an absolute request URI.");
        }

        var contentBytes = request.Content is null
            ? null
            : await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);

        var currentRequest = CloneRequest(
            request,
            request.RequestUri,
            request.Method,
            includeContent: contentBytes is not null,
            contentBytes,
            stripSensitiveHeaders: false);
        var secureTransportUsed = request.RequestUri.Scheme == Uri.UriSchemeHttps;
        var redirectHops = 0;

        while (true)
        {
            HttpResponseMessage response;
            try
            {
                response = await base.SendAsync(currentRequest, cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                currentRequest.Dispose();
                throw;
            }

            if (!TryGetRedirectTarget(response, currentRequest.RequestUri!, out var target))
            {
                response.RequestMessage = currentRequest;
                return response;
            }

            if (target.Scheme == Uri.UriSchemeHttp && secureTransportUsed)
            {
                var message = SecureTransportException.CreateDowngradeMessage(currentRequest.RequestUri!, target);
                response.Dispose();
                currentRequest.Dispose();
                throw new SecureTransportException(SecureTransportReason.Downgrade, message);
            }

            if (redirectHops >= MaxRedirectHops)
            {
                response.Dispose();
                currentRequest.Dispose();
                throw new SecureTransportException(
                    SecureTransportReason.RedirectOverflow,
                    SecureTransportException.CreateRedirectOverflowMessage(MaxRedirectHops));
            }

            var nextMethod = GetRedirectMethod(currentRequest.Method, response.StatusCode);
            var includeContent = contentBytes is not null && MethodPreservesContent(currentRequest.Method, response.StatusCode);
            var nextRequest = CloneRequest(
                currentRequest,
                target,
                nextMethod,
                includeContent,
                contentBytes,
                stripSensitiveHeaders: !IsSameOrigin(currentRequest.RequestUri!, target));

            response.Dispose();
            currentRequest.Dispose();

            secureTransportUsed |= target.Scheme == Uri.UriSchemeHttps;
            currentRequest = nextRequest;
            redirectHops++;
        }
    }

    private static bool TryGetRedirectTarget(HttpResponseMessage response, Uri currentUri, out Uri target)
    {
        target = currentUri;
        if (response.StatusCode is not (HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect))
        {
            return false;
        }

        var location = response.Headers.Location;
        if (location is null || !Uri.TryCreate(currentUri, location, out var resolved))
        {
            return false;
        }

        if (!string.Equals(resolved.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(resolved.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        target = resolved;
        return true;
    }

    private static HttpMethod GetRedirectMethod(HttpMethod method, HttpStatusCode statusCode)
    {
        if (statusCode == HttpStatusCode.SeeOther ||
            ((statusCode == HttpStatusCode.MovedPermanently || statusCode == HttpStatusCode.Found) && method == HttpMethod.Post))
        {
            return HttpMethod.Get;
        }

        return method;
    }

    private static bool MethodPreservesContent(HttpMethod method, HttpStatusCode statusCode)
    {
        return GetRedirectMethod(method, statusCode) == method;
    }

    private static HttpRequestMessage CloneRequest(
        HttpRequestMessage source,
        Uri requestUri,
        HttpMethod method,
        bool includeContent,
        byte[]? contentBytes,
        bool stripSensitiveHeaders)
    {
        var clone = new HttpRequestMessage(method, requestUri)
        {
            Version = source.Version,
            VersionPolicy = source.VersionPolicy,
        };

        foreach (var option in (IDictionary<string, object?>)source.Options)
        {
            ((IDictionary<string, object?>)clone.Options)[option.Key] = option.Value;
        }

        foreach (var header in source.Headers)
        {
            if (stripSensitiveHeaders && SensitiveHeaderNames.Contains(header.Key, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (includeContent && contentBytes is not null)
        {
            clone.Content = new ByteArrayContent(contentBytes);
            if (source.Content is not null)
            {
                foreach (var header in source.Content.Headers)
                {
                    clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }
        }

        return clone;
    }

    private static bool IsSameOrigin(Uri left, Uri right)
    {
        return string.Equals(left.Scheme, right.Scheme, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(left.IdnHost, right.IdnHost, StringComparison.OrdinalIgnoreCase) &&
            left.Port == right.Port;
    }
}
