using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;

namespace KodigoLab.VbEngine;

public static class VbReferenceManifest
{
    /// <summary>
    /// Core assemblies needed by Roslyn to compile VB.NET WinForms OOP code.
    /// Explicitly touching Operators ensures Microsoft.VisualBasic.Core.dll is retained in Blazor WASM.
    /// </summary>
    public static readonly Type[] AnchorTypes =
    [
        typeof(object),                                           // System.Private.CoreLib
        typeof(Console),                                          // System.Console
        typeof(Enumerable),                                       // System.Linq
        typeof(List<>),                                           // System.Collections
        typeof(Microsoft.VisualBasic.CompilerServices.Operators), // Microsoft.VisualBasic.Core
        typeof(System.Windows.Forms.Form),                        // KodigoLab.VbEngine
    ];

    public static readonly string[] WasmAssemblyNames =
    [
        "System.Private.CoreLib.dll",
        "System.Runtime.dll",
        "System.Console.dll",
        "System.Linq.dll",
        "System.Collections.dll",
        "System.ComponentModel.Primitives.dll",
        "Microsoft.VisualBasic.Core.dll",
        "KodigoLab.VbEngine.dll"
    ];

    /// <summary>
    /// Loads MetadataReferences from the local .NET runtime directory (for native unit tests).
    /// </summary>
    public static IReadOnlyList<MetadataReference> LoadFromLocalRuntime()
    {
        var refs = new List<MetadataReference>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void TryAdd(string? path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path) || !seen.Add(path)) return;
            refs.Add(MetadataReference.CreateFromFile(path));
        }

        foreach (var type in AnchorTypes)
        {
            TryAdd(type.Assembly.Location);
        }

        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location);
        if (!string.IsNullOrEmpty(runtimeDir))
        {
            foreach (var name in new[]
            {
                "System.Runtime.dll",
                "System.Collections.dll",
                "System.Linq.dll",
                "System.Console.dll",
                "System.ComponentModel.Primitives.dll",
                "Microsoft.VisualBasic.Core.dll",
                "netstandard.dll"
            })
            {
                TryAdd(Path.Combine(runtimeDir, name));
            }
        }

        return refs;
    }
}
