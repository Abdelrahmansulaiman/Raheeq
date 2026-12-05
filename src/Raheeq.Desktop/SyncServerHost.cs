using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Cryptography.X509Certificates;
using Raheeq.Infrastructure;

namespace Raheeq.Desktop;

public sealed class SyncServerHost(DbContextOptions<RaheeqDbContext> options) : IAsyncDisposable
{
    private WebApplication? app;
    public Uri? Address { get; private set; }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (app is not null) return;
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ApplicationName = typeof(SyncServerHost).Assembly.GetName().Name });
        // Development bootstrap only: bind locally until the certificate and pairing
        // material are provisioned. Never expose business data over unauthenticated HTTP.
        var cert = LoadCertificate();
        if (cert is not null) builder.WebHost.ConfigureKestrel(k => k.ListenAnyIP(5187, listen => listen.UseHttps(cert)));
        else builder.WebHost.UseUrls("http://127.0.0.1:5187");
        builder.Services.AddSingleton(options);
        builder.Services.AddCors(p => p.AddPolicy("pwa", policy => policy.WithOrigins("https://abdelrahmansulaiman.github.io").AllowAnyHeader().AllowAnyMethod()));
        app = builder.Build();
        app.UseCors("pwa");
        app.MapGet("/api/sync/health", () => Results.Ok(new { status = "ok", app = "Raheeq", protocol = 1 }));
        await app.StartAsync(cancellationToken);
        Address = new Uri(cert is null ? "http://127.0.0.1:5187" : "https://192.168.1.35:5187");
    }

    private static X509Certificate2? LoadCertificate()
    {
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser); store.Open(OpenFlags.ReadOnly);
        return store.Certificates.Find(X509FindType.FindByThumbprint, "AD00D98C3CD85D7624E9F63103FBC76A1C500F5F", false).OfType<X509Certificate2>().FirstOrDefault();
    }

    public async ValueTask DisposeAsync()
    {
        if (app is not null) await app.StopAsync();
        if (app is not null) await app.DisposeAsync();
        app = null;
    }
}
