using ImmichFrame.Core.Api;
using ImmichFrame.Core.Exceptions;
using ImmichFrame.Core.Helpers;
using ImmichFrame.Core.Interfaces;
using ImmichFrame.Core.Logic.AccountSelection;
using ImmichFrame.Core.Models;
using Microsoft.Extensions.Logging;

namespace ImmichFrame.Core.Logic;

public class MultiImmichFrameLogicDelegate : IImmichFrameLogic, IReloadableLogic
{
    private IReadOnlyDictionary<IAccountSettings, IAccountImmichFrameLogic> _accountToDelegate;
    private readonly IServerSettings _serverSettings;
    private readonly IAccountSelectionStrategy _accountSelectionStrategy;
    private readonly IAssetAccountTracker _tracker;
    private readonly Func<IAccountSettings, IAccountImmichFrameLogic> _logicFactory;
    private readonly ILogger<MultiImmichFrameLogicDelegate> _logger;
    private readonly object _reloadLock = new();

    public MultiImmichFrameLogicDelegate(IServerSettings serverSettings,
        Func<IAccountSettings, IAccountImmichFrameLogic> logicFactory, ILogger<MultiImmichFrameLogicDelegate> logger,
        IAccountSelectionStrategy accountSelectionStrategy, IAssetAccountTracker tracker)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _accountSelectionStrategy = accountSelectionStrategy;
        _serverSettings = serverSettings;
        _logicFactory = logicFactory;
        _tracker = tracker;
        _accountToDelegate = serverSettings.Accounts.ToDictionary(a => a, logicFactory);
        _accountSelectionStrategy.Initialize(_accountToDelegate.Values.ToList());
    }

    public void Reload(IEnumerable<IAccountSettings> accounts)
    {
        lock (_reloadLock)
        {
            _accountToDelegate = accounts.ToDictionary(a => a, _logicFactory);
            _tracker.Reset();
            _accountSelectionStrategy.Initialize(_accountToDelegate.Values.ToList());
            _logger.LogInformation("Account settings reloaded ({count} account(s))", _accountToDelegate.Count);
        }
    }

    public async Task<AssetResponseDto?> GetNextAsset() => (await _accountSelectionStrategy.GetNextAsset())?.ToAsset();

    public async Task<IEnumerable<AssetResponseDto>> GetAssets()
        => (await _accountSelectionStrategy.GetAssets()).Shuffle().Select(it => it.ToAsset());

    public Task<AssetResponseDto> GetAssetInfoById(Guid assetId)
        => WithTrackerFallback(assetId, async logic => (await logic.GetAssetInfoById(assetId)).WithAccount(logic));

    public Task<IEnumerable<AssetFaceResponseDto>> GetAssetFacesById(Guid assetId)
        => WithTrackerFallback(assetId, async logic => await logic.GetAssetFacesById(assetId));

    public Task<IEnumerable<AlbumResponseDto>> GetAlbumInfoById(Guid assetId)
        => WithTrackerFallback(assetId, logic => logic.GetAlbumInfoById(assetId));

    public Task<AssetResponse> GetAsset(Guid assetId, AssetTypeEnum? assetType = null, string? rangeHeader = null)
        => WithTrackerFallback(assetId, logic => logic.GetAsset(assetId, assetType, rangeHeader));

    // When the tracker has been reset (e.g. after a settings reload), ForAsset throws because the
    // Bloom filter is empty. Fall back to trying every current account so in-flight asset requests
    // from clients still succeed.
    private async Task<T> WithTrackerFallback<T>(Guid assetId, Func<IAccountImmichFrameLogic, Task<T>> f)
    {
        try
        {
            return await _accountSelectionStrategy.ForAsset(assetId, f);
        }
        catch (AssetNotFoundException)
        {
            IReadOnlyDictionary<IAccountSettings, IAccountImmichFrameLogic> snapshot;
            lock (_reloadLock) snapshot = _accountToDelegate;

            _logger.LogDebug("Tracker miss for asset {AssetId} — falling back to all {Count} account(s)", assetId, snapshot.Count);

            foreach (var logic in snapshot.Values)
            {
                try { return await f(logic); }
                catch { }
            }
            throw;
        }
    }

    public async Task<long> GetTotalAssets()
    {
        IReadOnlyDictionary<IAccountSettings, IAccountImmichFrameLogic> snapshot;
        lock (_reloadLock) snapshot = _accountToDelegate;
        var allInts = await Task.WhenAll(snapshot.Values.Select(account => account.GetTotalAssets()));
        return allInts.Sum();
    }

    public Task SendWebhookNotification(IWebhookNotification notification) =>
        WebhookHelper.SendWebhookNotification(notification, _serverSettings.GeneralSettings.Webhook);
}

public static class AccountAndAssetExtensions
{
    public static AssetResponseDto ToAsset(this (IAccountImmichFrameLogic, AssetResponseDto) accountAndAsset)
    {
        var (account, asset) = accountAndAsset;
        return asset.WithAccount(account);
    }

    public static AssetResponseDto WithAccount(this AssetResponseDto asset, IAccountImmichFrameLogic account)
    {
        asset.ImmichServerUrl = account.AccountSettings.ImmichServerUrl;
        return asset;
    }
}
