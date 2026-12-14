using System.Text.Json;
using Microsoft.JSInterop;
using Raheeq.Core;

namespace Raheeq.Mobile.Services;

public sealed class IndexedDbCloudStore(IJSRuntime js) : ICloudLocalStore
{
    private readonly Dictionary<string, JsonElement> original = [];
    private JsonElement? originalPreferences;
    public async Task PrepareBackupAsync(CancellationToken ct) => await js.InvokeVoidAsync("raheeqDb.cloudBackup", ct);
    public async Task<IReadOnlyList<CloudRow>> ReadAsync(CancellationToken ct)
    {
        original.Clear();
        foreach (var (kind, store) in new[] { ("order", "orders"), ("expense", "expenses"), ("purchase", "purchases") })
        {
            foreach (var entry in await js.InvokeAsync<JsonElement[]>("raheeqDb.getAll", ct, store))
            {
                // Use the existing payload shape, not the local synchronization metadata.
                var id = entry.GetProperty("id").GetGuid();
                if (id == Guid.Empty) throw new InvalidDataException("Empty local record ID");
                original.Add($"{kind}-{id:D}", entry);
            }
        }
        var mapped = original.Select(x =>
        {
            var (kind, id) = CloudRowCodec.Parse(x.Key);
            return kind switch
            {
                "order" => CloudRowCodec.Make(kind, id, x.Value.Deserialize<Order>(CloudRowCodec.Json)!),
                "expense" => CloudRowCodec.Make(kind, id, x.Value.Deserialize<Expense>(CloudRowCodec.Json)!),
                _ => CloudRowCodec.Make(kind, id, x.Value.Deserialize<Purchase>(CloudRowCodec.Json)!)
            };
        }).ToList();
        originalPreferences = await js.InvokeAsync<JsonElement?>("raheeqDb.getSettings", ct);
        if (originalPreferences is { ValueKind: JsonValueKind.Object } raw)
        {
            var s = raw.Deserialize<MobileBusinessSettings>(CloudRowCodec.Json)!;
            mapped.Add(CloudRowCodec.Make("preferences", CloudRowCodec.PreferencesId, new CloudBusinessPreferences(
                s.AcquisitionCostPerKg, s.DailyAdvertisingBudget, s.MountainRetailPrice, s.MountainWholesalePrice,
                s.WildflowerRetailPrice, s.WildflowerWholesalePrice)));
        }
        return mapped;
    }
    public async Task<bool> ApplyAsync(CloudRow row, CloudRow? expectedLocal, CancellationToken ct)
    {
        var (kind, id) = CloudRowCodec.Parse(row.Key);
        if (kind == "preferences")
        {
            var prefs = CloudRowCodec.Read<CloudBusinessPreferences>(row);
            return await js.InvokeAsync<bool>("raheeqDb.cloudApplyPreferences", ct, prefs, originalPreferences);
        }
        var store = kind switch { "order" => "orders", "expense" => "expenses", _ => "purchases" };
        using var payload = JsonDocument.Parse(row.Json);
        if (payload.RootElement.GetProperty("id").GetGuid() != id) throw new InvalidDataException("Cloud record ID mismatch");
        var expected = expectedLocal is null ? (JsonElement?)null : original[row.Key];
        return await js.InvokeAsync<bool>("raheeqDb.cloudApply", ct, store, id, payload.RootElement, expected);
    }
    public async Task<Dictionary<string, string>> ReadBaselineAsync(string scope, CancellationToken ct) =>
        await js.InvokeAsync<Dictionary<string, string>?>("raheeqDb.cloudBaseline", ct, scope) ?? [];
    public async Task SaveBaselineAsync(string scope, IReadOnlyDictionary<string, string> baseline, CancellationToken ct) =>
        await js.InvokeVoidAsync("raheeqDb.cloudSaveBaseline", ct, scope, baseline);
}
