// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

namespace Reporter.Core.Services;

/// <summary>
/// Identifies the security reason that stopped a feed transport redirect.
/// </summary>
public enum SecureTransportReason
{
    /// <summary>
    /// A redirect chain attempted to continue over unencrypted HTTP after HTTPS was used.
    /// </summary>
    Downgrade,

    /// <summary>
    /// The redirect chain exceeded the maximum number of followed hops.
    /// </summary>
    RedirectOverflow,
}
