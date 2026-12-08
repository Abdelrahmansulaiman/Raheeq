using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Raheeq.Core;
using Raheeq.Infrastructure;
using QRCoder;

namespace Raheeq.Desktop;

public sealed class SyncServerHost(DbContextOptions<RaheeqDbContext> options) : IAsyncDisposable, IMobileConnectionService
{
    private WebApplication? app;
    public Uri? Address { get; private set; }
    public CertificateInfo? Certificate { get; private set; }
    public PairingService Pairing { get; } = new();

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (app is not null) return;
        var ip = CertificateProvisioner.GetLanAddress();
        Certificate = CertificateProvisioner.EnsureCertificate(ip);
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ApplicationName = typeof(SyncServerHost).Assembly.GetName().Name });
        builder.WebHost.ConfigureKestrel(k => { k.Limits.MaxRequestBodySize = 5 * 1024 * 1024; k.ListenAnyIP(5187, listen => listen.UseHttps(Certificate.ServerCertificate)); });
        builder.Services.AddCors(p => p.AddPolicy("pwa", policy => policy.WithOrigins("https://abdelrahmansulaiman.github.io").WithMethods("GET", "POST", "OPTIONS").WithHeaders("authorization", "content-type")));
        app = builder.Build(); app.UseCors("pwa");
        app.MapGet("/api/sync/health", () => Results.Ok(new { status = "ok", app = "Raheeq", protocol = 2, server = Environment.MachineName }));
        app.MapGet("/api/sync/root-certificate", () => Results.File(Certificate.RootCertificatePath, "application/pkix-cert", "Raheeq-Root-CA.cer"));
        app.MapPost("/api/sync/pair", (PairRequest request) => { if (request.Protocol != 2 || string.IsNullOrWhiteSpace(request.DeviceId)) return Results.BadRequest(Error("protocol_or_device", "Unsupported protocol or missing device.")); var token = Pairing.Pair(request.DeviceId, request.DeviceName, request.Token); return token is null ? Results.Json(Error("pairing_denied", "Pairing token is invalid or expired."), statusCode: 401) : Results.Ok(new PairResponse(request.DeviceId, token, Environment.MachineName, 2)); });
        app.MapPost("/api/sync/push", async (HttpContext context, SyncPushRequest request, CancellationToken ct) => { if (!Authorized(context, request.DeviceId, request.RequestId)) return Results.Json(Error("unauthorized", "Device is not paired or request was replayed."), statusCode: 401); if (request.Protocol != 2) return Results.BadRequest(Error("protocol", "Unsupported synchronization protocol.")); return Results.Ok(await new SynchronizationService(options).PushAsync(request.Payload, ct)); });
        app.MapPost("/api/sync/pull", async (HttpContext context, SyncPullRequest request, CancellationToken ct) => { if (!Authorized(context, request.DeviceId, request.RequestId)) return Results.Json(Error("unauthorized", "Device is not paired or request was replayed."), statusCode: 401); if (request.Protocol != 2) return Results.BadRequest(Error("protocol", "Unsupported synchronization protocol.")); return Results.Ok(await new SynchronizationService(options).PullAsync(ct)); });
        app.MapPost("/api/sync/ack", (HttpContext context, SyncPullRequest request) => Authorized(context, request.DeviceId, request.RequestId) ? Results.Ok(new { committed = true }) : Results.Unauthorized());
        await app.StartAsync(cancellationToken); Address = new Uri($"https://{ip}:5187");
    }

    public PairingOffer CreatePairingOffer() => Pairing.CreateOffer(Address ?? throw new InvalidOperationException("Sync server is not running."));
    string? IMobileConnectionService.Address => Address?.ToString();
    public string? RootCertificatePath => Certificate?.RootCertificatePath;
    public string? RootThumbprint => Certificate?.RootThumbprint;
    public IReadOnlyList<string> PairedDevices => Pairing.Devices.Where(x => !x.Revoked).Select(x => $"{x.DeviceId}|{x.Name}").ToList();
    public MobileConnectionSetup CreatePairingSetup() { var offer = CreatePairingOffer(); using var data = QRCodeGenerator.GenerateQrCode(System.Text.Json.JsonSerializer.Serialize(new { url = offer.Address, token = offer.Token, protocol = 2 }), QRCodeGenerator.ECCLevel.Q); var png = new PngByteQRCode(data).GetGraphic(8); return new(offer.Address, offer.Token, offer.ExpiresAt, RootCertificatePath!, RootThumbprint!, "data:image/png;base64," + Convert.ToBase64String(png)); }
    public void Revoke(string deviceId) => Pairing.Revoke(deviceId);
    private bool Authorized(HttpContext context, string deviceId, string requestId) { var header = context.Request.Headers.Authorization.ToString(); var bearer = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : null; return Pairing.Authenticate(deviceId, bearer, requestId); }
    private static object Error(string code, string message) => new { error = new { code, message } };
    public async ValueTask DisposeAsync() { if (app is not null) { await app.StopAsync(); await app.DisposeAsync(); app = null; } }
}
