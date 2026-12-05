using Microsoft.Extensions.DependencyInjection;
using Raheeq.Core;
using Raheeq.Infrastructure;
using System.Windows;

namespace Raheeq.Desktop;
public partial class App : Application
{
 protected override async void OnStartup(StartupEventArgs e)
 {
  base.OnStartup(e); await DatabaseBootstrap.InitializeAsync();
  var services = new ServiceCollection(); services.AddWpfBlazorWebView(); services.AddSingleton(DatabaseBootstrap.CreateOptions()); services.AddSingleton<IBusinessStore, SqliteBusinessStore>();
#if DEBUG
  services.AddBlazorWebViewDeveloperTools();
#endif
  new MainWindow(services.BuildServiceProvider()).Show();
 }
}
