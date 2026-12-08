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
        Assert.Contains("if (!current) await putInternal(store, incoming, false)", script, StringComparison.Ordinal);
    }

    [Fact]
    public void OrdersPageDefaultsToShowingEveryPersistedStatus()
    {
        var page = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Raheeq.Mobile", "Pages", "Orders.razor"));
        Assert.Contains("string filter=\"all\"", page, StringComparison.Ordinal);
        Assert.Contains("\"all\"=>orders", page, StringComparison.Ordinal);
        Assert.Contains("استرجاع الطلبات القديمة", page, StringComparison.Ordinal);
    }
}
