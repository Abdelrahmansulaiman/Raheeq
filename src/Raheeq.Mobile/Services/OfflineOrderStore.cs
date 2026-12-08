using Microsoft.JSInterop;
using Raheeq.Core;

namespace Raheeq.Mobile.Services;

public sealed class OfflineOrderStore(IJSRuntime js)
{
    public ValueTask<MobileBusinessSettings?> GetSettingsAsync() => js.InvokeAsync<MobileBusinessSettings?>("raheeqDb.getSettings");
    public ValueTask SaveSettingsAsync(MobileBusinessSettings settings) => js.InvokeVoidAsync("raheeqDb.putSettings", settings);
    public ValueTask SaveAsync(Order order) => js.InvokeVoidAsync("raheeqDb.put", "orders", order);
    public async ValueTask<List<Order>> GetAllAsync() => await js.InvokeAsync<List<Order>>("raheeqDb.getAll", "orders") ?? [];
    public ValueTask<int> PendingCountAsync() => js.InvokeAsync<int>("raheeqDb.pendingCount");
    public ValueTask SaveExpenseAsync(Expense expense) => js.InvokeVoidAsync("raheeqDb.put", "expenses", expense);
    public async ValueTask<List<Expense>> GetExpensesAsync() => await js.InvokeAsync<List<Expense>>("raheeqDb.getAll", "expenses") ?? [];
    public ValueTask SavePurchaseAsync(Purchase purchase) => js.InvokeVoidAsync("raheeqDb.put", "purchases", purchase);
    public async ValueTask<List<Purchase>> GetPurchasesAsync() => await js.InvokeAsync<List<Purchase>>("raheeqDb.getAll", "purchases") ?? [];
    public ValueTask ExportPendingAsync() => js.InvokeVoidAsync("raheeqDb.exportPending");
    public ValueTask<MobileSyncStatus?> PairAsync(string url, string token) => js.InvokeAsync<MobileSyncStatus?>("raheeqDb.pair", url, token);
    public ValueTask<MobileSyncStatus?> SyncNowAsync() => js.InvokeAsync<MobileSyncStatus?>("raheeqDb.syncNow");
    public ValueTask<MobileSyncStatus?> GetSyncStatusAsync() => js.InvokeAsync<MobileSyncStatus?>("raheeqDb.config");
    public ValueTask StartAutomaticSyncAsync() => js.InvokeVoidAsync("raheeqDb.startAutoSync");
    public ValueTask<RecoveryPreview> PreviewRecoveryAsync() => js.InvokeAsync<RecoveryPreview>("raheeqDb.previewRecovery");
    public ValueTask<RecoveryPreview> StageRecoveryJsonAsync(string json, string fileName) => js.InvokeAsync<RecoveryPreview>("raheeqDb.stageRecoveryJson", json, fileName);
    public ValueTask<RecoveryResult> CommitRecoveryAsync() => js.InvokeAsync<RecoveryResult>("raheeqDb.commitRecovery");
    public ValueTask ExportRecoveryBackupAsync() => js.InvokeVoidAsync("raheeqDb.exportRecoveryBackup");
}

public sealed class MobileBusinessSettings
{
    public string Id { get; set; } = "business";
    public decimal MountainRetailPrice { get; set; } = 130m;
    public decimal MountainWholesalePrice { get; set; } = 55m;
    public decimal WildflowerRetailPrice { get; set; } = 100m;
    public decimal WildflowerWholesalePrice { get; set; } = 55m;
    public decimal AcquisitionCostPerKg { get; set; } = 20m;
    public decimal WestBankDelivery { get; set; } = 20m;
    public decimal JerusalemDelivery { get; set; } = 30m;
    public decimal InsideDelivery { get; set; } = 70m;
    public decimal DailyAdvertisingBudget { get; set; } = 50m;
    public decimal MonthlyProfitTarget { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.Now;
    public long Version { get; set; } = 1;
}

public sealed class MobileSyncStatus
{
    public string? Url { get; set; }
    public string? ServerName { get; set; }
    public DateTimeOffset? LastSuccess { get; set; }
    public string? LastError { get; set; }
    public int Sent { get; set; }
    public int Received { get; set; }
    public List<Guid> Conflicts { get; set; } = [];
    public string? AccessToken { get; set; }
}

public sealed class RecoveryPreview
{
    public int Discovered { get; set; }
    public int Recoverable { get; set; }
    public int Skipped { get; set; }
    public int Conflicted { get; set; }
    public int OrdersDiscovered { get; set; }
    public List<string> Sources { get; set; } = [];
}

public sealed class RecoveryResult
{
    public int Recovered { get; set; }
    public int Skipped { get; set; }
    public int Conflicted { get; set; }
}
