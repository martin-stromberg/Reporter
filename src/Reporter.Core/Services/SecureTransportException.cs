// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

namespace Reporter.Core.Services;

/// <summary>
/// Represents a feed transport failure caused by a security-relevant redirect decision.
/// </summary>
public class SecureTransportException : HttpRequestException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SecureTransportException"/> class.
    /// </summary>
    /// <param name="reason">The machine-readable security reason.</param>
    /// <param name="message">The redacted technical message.</param>
    public SecureTransportException(SecureTransportReason reason, string message)
        : base(message)
    {
        Reason = reason;
    }

    /// <summary>
    /// Gets the machine-readable security reason.
    /// </summary>
    public SecureTransportReason Reason { get; }

    /// <summary>
    /// Creates the redacted message for a refused HTTPS-to-HTTP redirect.
    /// </summary>
    /// <param name="source">The redirect source URI.</param>
    /// <param name="target">The redirect target URI.</param>
    /// <returns>A message containing only scheme, host and port information.</returns>
    internal static string CreateDowngradeMessage(Uri source, Uri target)
    {
        return $"Refused redirect from {FormatEndpoint(source)} to {FormatEndpoint(target)} because it would downgrade the connection from HTTPS to unencrypted HTTP.";
    }

    /// <summary>
    /// Creates the redacted message for a redirect chain that exceeded the hop limit.
    /// </summary>
    /// <param name="maxRedirectHops">The maximum number of followed redirect hops.</param>
    /// <returns>A message containing no URL details.</returns>
    internal static string CreateRedirectOverflowMessage(int maxRedirectHops)
    {
        return $"Refused to follow more than {maxRedirectHops} feed redirects.";
    }

    private static string FormatEndpoint(Uri uri)
    {
        var host = uri.IdnHost;
        return uri.IsDefaultPort
            ? $"{uri.Scheme}://{host}"
            : $"{uri.Scheme}://{host}:{uri.Port}";
    }
}
