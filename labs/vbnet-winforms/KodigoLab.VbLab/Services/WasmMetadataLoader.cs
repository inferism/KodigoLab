using System.Text.Json;
using KodigoLab.VbEngine;
using Microsoft.CodeAnalysis;

namespace KodigoLab.VbLab.Services;

public sealed class WasmMetadataLoader(HttpClient http)
{
    private IReadOnlyList<MetadataReference>? _cached;

    public async Task<IReadOnlyList<MetadataReference>> GetReferencesAsync()
    {
        if (_cached is not null) return _cached;

        var fingerprintedMap = await LoadFingerprintedMapAsync();
        var refs = new List<MetadataReference>();
        var assemblyNames = VbReferenceManifest.WasmAssemblyNames
            .Concat(["netstandard.dll"])
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var logicalName in assemblyNames)
        {
            var actualFile = fingerprintedMap.TryGetValue(logicalName, out var mapped)
                ? mapped
                : logicalName;

            using var response = await http.GetAsync($"_framework/{actualFile}");
            if (!response.IsSuccessStatusCode) continue;

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            ms.Position = 0;
            refs.Add(MetadataReference.CreateFromStream(ms));
        }

        _cached = refs;
        return _cached;
    }

    private async Task<Dictionary<string, string>> LoadFingerprintedMapAsync()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var response = await http.GetAsync("_framework/blazor.boot.json");
            if (!response.IsSuccessStatusCode) return map;

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            if (!doc.RootElement.TryGetProperty("resources", out var resources)) return map;
            if (!resources.TryGetProperty("fingerprinting", out var fingerprinting)) return map;

            foreach (var prop in fingerprinting.EnumerateObject())
            {
                var logical = prop.Value.GetString();
                if (!string.IsNullOrEmpty(logical) && !string.IsNullOrEmpty(prop.Name))
                {
                    map[logical] = prop.Name;
                }
            }
        }
        catch
        {
            // Fall back to un-fingerprinted assembly filenames in local dev
        }
        return map;
    }
}
