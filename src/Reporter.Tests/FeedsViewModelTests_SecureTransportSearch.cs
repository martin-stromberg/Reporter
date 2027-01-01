// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Reporter.Core.Resources.Strings;
using Reporter.Core.Services;
using Reporter.Core.ViewModels;
using Reporter.Data.Repositories;

namespace Reporter.Tests;

/// <summary>
/// Contains visible secure transport search error tests for the <see cref="FeedsViewModel"/> class.
/// </summary>
public class FeedsViewModelTests_SecureTransportSearch : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly FeedRepository _feedRepository;
    private readonly CategoryRepository _categoryRepository;
    private readonly FakeFeedSyncService _syncService = new();
    private readonly FakeFeedSearchService _searchService = new();
    private readonly FakeFeedIconService _feedIconService = new();
    private readonly FakeFeedHttpsUpgradeService _upgradeService = new();
    private readonly FakeNetworkStatusService _networkStatusService = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="FeedsViewModelTests_SecureTransportSearch"/> class.
    /// </summary>
    public FeedsViewModelTests_SecureTransportSearch()
    {
        _factory = new TestDbContextFactory();
        _feedRepository = new FeedRepository(_factory, new FakeItemContentStore());
        _categoryRepository = new CategoryRepository(_factory);
    }

    /// <summary>
    /// Disposes the test factory.
    /// </summary>
    public void Dispose()
    {
        _factory.Dispose();
    }

    /// <summary>
    /// Verifies that a downgrade in search gets the localized security explanation.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SearchAsync_DowngradeRedirect_SurfacesSecureTransportError()
    {
        _searchService.NextException = new SecureTransportException(SecureTransportReason.Downgrade, "downgrade");
        var viewModel = CreateViewModel();
        viewModel.NewUrl = "https://example.com/feed";

        await viewModel.SearchCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.FeedErrorKindHttpsDowngradeBlocked, viewModel.SearchErrorMessage);
    }

    /// <summary>
    /// Verifies that redirect overflow stays in the generic search failure channel.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SearchAsync_RedirectOverflow_UsesGenericSearchError()
    {
        _searchService.NextException = new SecureTransportException(SecureTransportReason.RedirectOverflow, "overflow");
        var viewModel = CreateViewModel();
        viewModel.NewUrl = "https://example.com/feed";

        await viewModel.SearchCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.FeedSearchUnavailable, viewModel.SearchErrorMessage);
    }

    private FeedsViewModel CreateViewModel()
    {
        return new FeedsViewModel(
            _feedRepository,
            _categoryRepository,
            _syncService,
            _searchService,
            _feedIconService,
            _upgradeService,
            _networkStatusService);
    }
}
