using KodigoLab.VbEngine;
using Microsoft.CodeAnalysis;

namespace KodigoLab.VbLab.Services;

public sealed class WasmMetadataLoader(HttpClient http)
{
    private IReadOnlyList<MetadataReference>? _cached;

    public async Task<IReadOnlyList<MetadataReference>> GetReferencesAsync()
    {
        if (_cached is not null) return _cached;

        var refs = new List<MetadataReference>();
        var assemblyNames = VbReferenceManifest.WasmAssemblyNames
            .Concat(["netstandard.dll"])
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var file in assemblyNames)
        {
            using var response = await http.GetAsync($"_framework/{file}");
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
}
