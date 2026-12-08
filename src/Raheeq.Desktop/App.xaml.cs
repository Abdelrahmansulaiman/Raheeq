using Microsoft.Extensions.DependencyInjection;
using Raheeq.Core;
using Raheeq.Infrastructure;
using System.Windows;

namespace Raheeq.Desktop;
public partial class App : Application
{
 private SyncServerHost? syncServer;
 protected override async void OnStartup(StartupEventArgs e)
 {
  base.OnStartup(e); await DatabaseBootstrap.InitializeAsync();
  var services = new ServiceCollection(); services.AddWpfBlazorWebView(); var options=DatabaseBootstrap.CreateOptions(); services.AddSingleton(options); services.AddSingleton<IBusinessStore, SqliteBusinessStore>();
#if DEBUG
  services.AddBlazorWebViewDeveloperTools();
#endif
  syncServer=new SyncServerHost(options); await syncServer.StartAsync(); services.AddSingleton(syncServer); Exit += async (_,_) => { if(syncServer is not null) await syncServer.DisposeAsync(); }; new MainWindow(services.BuildServiceProvider()).Show();
 }
}
