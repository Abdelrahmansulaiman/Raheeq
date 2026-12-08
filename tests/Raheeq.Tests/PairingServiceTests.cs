using Raheeq.Desktop;

namespace Raheeq.Tests;

public sealed class PairingServiceTests
{
    [Fact]
    public void PairingTokenIsSingleUseAndAuthenticationRejectsReplayAndRevocation()
    {
        var directory = Path.Combine(Path.GetTempPath(), "raheeq-pairing-tests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "devices.json");
        try
        {
            var service = new PairingService(path);
            var offer = service.CreateOffer(new Uri("https://192.168.1.2:5187"));
            var accessToken = service.Pair("iphone-1", "iPhone", offer.Token);
            Assert.NotNull(accessToken);
            Assert.Null(service.Pair("iphone-2", "iPhone", offer.Token));
            Assert.True(service.Authenticate("iphone-1", accessToken, "request-1"));
            Assert.False(service.Authenticate("iphone-1", accessToken, "request-1"));
            service.Revoke("iphone-1");
            Assert.False(service.Authenticate("iphone-1", accessToken, "request-2"));
            Assert.DoesNotContain(accessToken!, File.ReadAllText(path));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
}
