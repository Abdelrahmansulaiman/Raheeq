using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Raheeq.Mobile;
using Raheeq.Mobile.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<OfflineOrderStore>();
builder.Services.AddScoped<Raheeq.Core.ICloudLocalStore, IndexedDbCloudStore>();

await builder.Build().RunAsync();
