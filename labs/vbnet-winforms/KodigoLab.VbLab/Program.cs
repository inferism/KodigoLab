using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using KodigoLab.VbEngine;
using KodigoLab.VbLab;
using KodigoLab.VbLab.Services;

// Ensure VB runtime anchor assemblies are retained in the WASM bundle
_ = VbReferenceManifest.AnchorTypes.Length;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<WasmMetadataLoader>();

await builder.Build().RunAsync();
