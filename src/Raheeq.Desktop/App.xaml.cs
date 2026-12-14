using Microsoft.Extensions.DependencyInjection;
using Raheeq.Core;
using Raheeq.Infrastructure;
using System.Windows;
using System.IO;

namespace Raheeq.Desktop;
public partial class App : Application
{
 private SyncServerHost? syncServer;
 protected override async void OnStartup(StartupEventArgs e)
 {
  base.OnStartup(e);
  try
  {
  await DatabaseBootstrap.InitializeAsync();
  var services = new ServiceCollection(); services.AddWpfBlazorWebView(); var options=DatabaseBootstrap.CreateOptions(); services.AddSingleton(options); services.AddSingleton<IBusinessStore, SqliteBusinessStore>();
  services.AddSingleton<ICloudLocalStore>(new SqliteCloudStore(options, Path.Combine(DatabaseBootstrap.DataRoot, "FirebaseSync")));
#if DEBUG
  services.AddBlazorWebViewDeveloperTools();
#endif
  syncServer=new SyncServerHost(options); await syncServer.StartAsync(); services.AddSingleton(syncServer); services.AddSingleton<IMobileConnectionService>(syncServer); Exit += async (_,_) => { if(syncServer is not null) await syncServer.DisposeAsync(); }; new MainWindow(services.BuildServiceProvider()).Show();
  }
  catch(Exception ex)
  {
   var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Raheeq");Directory.CreateDirectory(dir);await File.WriteAllTextAsync(Path.Combine(dir,"startup-error.log"),ex.ToString());MessageBox.Show(ex.Message,"تعذر تشغيل رحيق",MessageBoxButton.OK,MessageBoxImage.Error);Shutdown(-1);
  }
 }
}
