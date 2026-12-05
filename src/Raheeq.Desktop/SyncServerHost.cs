using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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
        builder.WebHost.UseUrls("http://127.0.0.1:5187");
        builder.Services.AddSingleton(options);
        builder.Services.AddCors(p => p.AddPolicy("pwa", policy => policy.WithOrigins("https://abdelrahmansulaiman.github.io").AllowAnyHeader().AllowAnyMethod()));
        app = builder.Build();
        app.UseCors("pwa");
        app.MapGet("/api/sync/health", () => Results.Ok(new { status = "ok", app = "Raheeq", protocol = 1 }));
        await app.StartAsync(cancellationToken);
        Address = new Uri("http://127.0.0.1:5187");
    }

    public async ValueTask DisposeAsync()
    {
        if (app is not null) await app.StopAsync();
        if (app is not null) await app.DisposeAsync();
        app = null;
    }
}
