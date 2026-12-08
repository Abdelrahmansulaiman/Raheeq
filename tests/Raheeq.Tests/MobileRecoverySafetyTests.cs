namespace Raheeq.Tests;

public sealed class MobileRecoverySafetyTests
{
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Raheeq.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root was not found.");
    }

    [Fact]
    public void IndexedDbUpgradeAndRecoveryContainNoDestructiveStorageCalls()
    {
        var script = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Raheeq.Mobile", "wwwroot", "js", "raheeq-db.js"));
        Assert.DoesNotContain("deleteDatabase", script, StringComparison.Ordinal);
        Assert.DoesNotContain("deleteObjectStore", script, StringComparison.Ordinal);
        Assert.DoesNotContain(".clear(", script, StringComparison.Ordinal);
        Assert.Contains("previewRecovery", script, StringComparison.Ordinal);
        Assert.Contains("backupRecoveryPlan", script, StringComparison.Ordinal);
        Assert.Contains("if (!current) await putInternal(store", script, StringComparison.Ordinal);
        Assert.Contains("else if (JSON.stringify(current) !== JSON.stringify(incoming)", script, StringComparison.Ordinal);
    }

    [Fact]
    public void OrdersPageDefaultsToShowingEveryPersistedStatusAndRecoveryLivesInSettings()
    {
        var page = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Raheeq.Mobile", "Pages", "Orders.razor"));
        Assert.Contains("string filter=\"all\"", page, StringComparison.Ordinal);
        Assert.Contains("\"all\"=>orders", page, StringComparison.Ordinal);
        Assert.DoesNotContain("استرجاع الطلبات القديمة", page, StringComparison.Ordinal);
        var settings = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Raheeq.Mobile", "Pages", "Settings.razor"));
        Assert.Contains("RecoverySettingsPanel", settings, StringComparison.Ordinal);
    }

    [Fact]
    public void FirstSynchronizationBacksUpAndIncludesLegacyRows()
    {
        var script = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Raheeq.Mobile", "wwwroot", "js", "raheeq-db.js"));
        Assert.Contains("ensureInitialSyncBackup(c)", script, StringComparison.Ordinal);
        Assert.Contains("x.syncProtocol !== 2", script, StringComparison.Ordinal);
        Assert.Contains("kind: 'pre-first-sync'", script, StringComparison.Ordinal);
        Assert.Contains("/api/sync/ack", script, StringComparison.Ordinal);
    }
}
