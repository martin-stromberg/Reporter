// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

namespace Reporter.Core.Models;

/// <summary>
/// Positive guard for image values handed to native platform image controls.
/// Native image loaders bypass the shared feed transport pipeline (redirect
/// matrix, downgrade rejection, hop limit) and may follow server-side redirects
/// or downgrades on their own. Remote HTTP and HTTPS URLs are therefore never
/// returned for native display; only explicit non-network values such as local
/// file/app-data paths or inline <c>data:</c> images pass through.
/// </summary>
public static class SecureRemoteImageUrl
{
    private static readonly HashSet<string> AllowedNonNetworkSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "data",
        "file",
        "ms-appx",
        "ms-appdata",
    };

    /// <summary>
    /// Returns the value when it denotes a non-network image source that is safe
    /// to hand to a native image control. Absolute network URLs — including
    /// HTTPS — are discarded because native loaders fetch them outside the
    /// shared transport pipeline.
    /// </summary>
    /// <param name="url">The image or favicon value, or <see langword="null"/>.</param>
    /// <returns>The value for local/inline non-network sources; otherwise <see langword="null"/>.</returns>
    public static string? ForDisplay(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            url.StartsWith("//", StringComparison.Ordinal) ||
            url.StartsWith("\\\\", StringComparison.Ordinal))
        {
            return null;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            // Relative values are platform-local resource or file paths, not
            // remote URLs. A network-path reference was rejected above.
            return url;
        }

        return AllowedNonNetworkSchemes.Contains(uri.Scheme) ? url : null;
    }
}
