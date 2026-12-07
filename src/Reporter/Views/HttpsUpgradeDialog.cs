// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Globalization;
using Reporter.Core.Resources.Strings;

namespace Reporter.Views;

/// <summary>
/// Shared presenter for the HTTPS upgrade confirmation shown by the feed add
/// and edit pages. It centralizes both the localized platform dialog and the
/// security-redacted host/port formatting.
/// </summary>
internal static class HttpsUpgradeDialog
{
    /// <summary>
    /// Asks whether the positively probed HTTPS variant should be used. The
    /// message deliberately names only the host and non-default port — never
    /// the path, query, fragment or credentials.
    /// </summary>
    /// <param name="page">The page that displays the platform alert.</param>
    /// <param name="candidateUrl">The schema-swapped HTTPS candidate URL.</param>
    /// <returns>A task that represents the asynchronous operation. The task result is <see langword="true"/> when the user accepts HTTPS.</returns>
    public static Task<bool> ConfirmAsync(ContentPage page, string candidateUrl)
    {
        return page.DisplayAlertAsync(
            AppResources.FeedHttpsUpgradePromptTitle,
            string.Format(CultureInfo.CurrentCulture, AppResources.FeedHttpsUpgradePromptMessage, FormatHostPort(candidateUrl)),
            AppResources.ButtonYes,
            AppResources.ButtonNo);
    }

    /// <summary>
    /// Formats the security-redacted host and non-default port for the prompt.
    /// </summary>
    /// <param name="url">The candidate URL to redact.</param>
    /// <returns>The IDN host plus a non-default port, or an empty string for an invalid URL.</returns>
    internal static string FormatHostPort(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return string.Empty;
        }

        return uri.IsDefaultPort ? uri.IdnHost : $"{uri.IdnHost}:{uri.Port}";
    }
}
