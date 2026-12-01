// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

namespace Reporter.Data.Entities;

/// <summary>
/// Represents the deduplication key of an automatically deleted item: feeds
/// that keep serving the removed article must not reimport it as unread.
/// </summary>
public class ItemTombstone
{
    /// <summary>
    /// Gets or sets the unique identifier of the tombstone.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the feed identifier the deleted item belonged to.
    /// </summary>
    public Guid FeedId { get; set; }

    /// <summary>
    /// Gets or sets the original GUID or hash of the deleted item.
    /// </summary>
    public string GuidOrHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the timestamp when the item was deleted.
    /// </summary>
    public DateTime DeletedAt { get; set; }

    /// <summary>
    /// Gets or sets the feed the deleted item belonged to.
    /// </summary>
    public Feed Feed { get; set; } = null!;
}
