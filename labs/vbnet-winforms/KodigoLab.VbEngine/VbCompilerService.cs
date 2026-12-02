using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.VisualBasic;

namespace KodigoLab.VbEngine;

public sealed record VbDiagnostic(
    string Id,
    string Message,
    int Line,
    int Column,
    string Severity,
    string FileName);

public sealed record VbCompileResult(
    bool Success,
    Assembly? Assembly,
    VisualBasicCompilation Compilation,
    IReadOnlyList<VbDiagnostic> Diagnostics);

public sealed class VbRuntimeSession
{
    public Form Form { get; }
    public WinFormsRuntimeContext Context { get; }

    internal VbRuntimeSession(Form form, WinFormsRuntimeContext context)
    {
        Form = form;
        Context = context;
    }

    public T? GetControl<T>(string name) where T : Control =>
        Form.Controls.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)) as T;

    public string? ClickButton(string name, int maxLoopSteps = 50_000)
    {
        var button = GetControl<Button>(name);
        if (button is null) return $"Control '{name}' not found.";

        return ExecuteGuarded(() => button.PerformClick(), maxLoopSteps);
    }

    public string? SetText(string controlName, string value, int maxLoopSteps = 50_000)
    {
        var ctrl = GetControl<Control>(controlName);
        if (ctrl is null) return $"Control '{controlName}' not found.";

        return ExecuteGuarded(() => ctrl.Text = value ?? string.Empty, maxLoopSteps);
    }

    public string? SelectItem(string controlName, string itemText, int maxLoopSteps = 50_000)
    {
        var ctrl = GetControl<Control>(controlName);
        if (ctrl is null) return $"Control '{controlName}' not found.";

        return ExecuteGuarded(() =>
        {
            switch (ctrl)
            {
                case ComboBox combo:
                    combo.Text = itemText ?? string.Empty;
                    break;
                case ListBox list:
                    for (var i = 0; i < list.Items.Count; i++)
                    {
                        if (string.Equals(list.Items[i]?.ToString(), itemText, StringComparison.OrdinalIgnoreCase))
                        {
                            list.SelectedIndex = i;
                            return;
                        }
                    }
                    list.SelectedIndex = -1;
                    break;
                default:
                    throw new InvalidOperationException($"Control '{controlName}' does not support item selection.");
            }
        }, maxLoopSteps);
    }

    public string? SelectIndex(string controlName, int index, int maxLoopSteps = 50_000)
    {
        var ctrl = GetControl<Control>(controlName);
        if (ctrl is null) return $"Control '{controlName}' not found.";

        return ExecuteGuarded(() =>
        {
            switch (ctrl)
            {
                case ComboBox combo:
                    combo.SelectedIndex = index;
                    break;
                case ListBox list:
                    list.SelectedIndex = index;
                    break;
                default:
                    throw new InvalidOperationException($"Control '{controlName}' does not support index selection.");
            }
        }, maxLoopSteps);
    }

    public string? ExecuteGuarded(Action action, int maxLoopSteps = 50_000)
    {
        try
        {
            ExecutionGuard.Reset(maxLoopSteps);
            using var _ = Context.Enter();
            action();
            return null;
        }
        catch (TargetInvocationException tie) when (tie.InnerException is not null)
        {
            return tie.InnerException.Message;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }
}

public static class VbCompilerService
{
    private static readonly GlobalImport[] StandardImports =
    [
        GlobalImport.Parse("System"),
        GlobalImport.Parse("System.Collections.Generic"),
        GlobalImport.Parse("System.Linq"),
        GlobalImport.Parse("System.Windows.Forms"),
        GlobalImport.Parse("Microsoft.VisualBasic")
    ];

    public static VbCompileResult Compile(
        string userCode,
        FormSpec formSpec,
        IEnumerable<MetadataReference> references)
    {
        var parseOptions = VisualBasicParseOptions.Default.WithLanguageVersion(LanguageVersion.VisualBasic16_9);

        var designerSource = DesignerCodeGenerator.Generate(formSpec);
        var designerTree = VisualBasicSyntaxTree.ParseText(designerSource, parseOptions, path: "Form1.Designer.vb");
        var userTree = VisualBasicSyntaxTree.ParseText(userCode ?? string.Empty, parseOptions, path: "Form1.vb");

        // Keep original line numbers intact if syntax errors exist before rewriting loops
        var parseErrors = userTree.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToList();

        var effectiveUserTree = parseErrors.Count == 0
            ? userTree.WithRootAndOptions(new LoopGuardRewriter().Visit(userTree.GetRoot())!, parseOptions)
            : userTree;

        var options = new VisualBasicCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary,
            globalImports: StandardImports,
            optionExplicit: true,
            optionInfer: true,
            optionStrict: OptionStrict.Off);

        var compilation = VisualBasicCompilation.Create(
            assemblyName: $"KodigoUserCode_{Guid.NewGuid():N}",
            syntaxTrees: [designerTree, effectiveUserTree],
            references: references,
            options: options);

        using var ms = new MemoryStream();
        var emitResult = compilation.Emit(ms);

        var diagnostics = emitResult.Diagnostics
            .Where(d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
            .Select(d =>
            {
                var span = d.Location.GetLineSpan();
                return new VbDiagnostic(
                    Id: d.Id,
                    Message: d.GetMessage(),
                    Line: span.StartLinePosition.Line + 1,
                    Column: span.StartLinePosition.Character + 1,
                    Severity: d.Severity.ToString(),
                    FileName: string.IsNullOrEmpty(span.Path) ? "Form1.vb" : span.Path);
            })
            .ToList();

        if (!emitResult.Success)
        {
            return new VbCompileResult(false, null, compilation, diagnostics);
        }

        // shortcut: Mono WASM does not aggressively GC collected ALCs; unique assembly names work reliably and page reload clears memory.
        var assembly = Assembly.Load(ms.ToArray());
        return new VbCompileResult(true, assembly, compilation, diagnostics);
    }

    public static (VbRuntimeSession? Session, string? RuntimeError) CreateSession(
        Assembly compiledAssembly,
        Action? onStateChanged = null,
        int maxLoopSteps = 50_000)
    {
        var formType = compiledAssembly.GetTypes()
            .FirstOrDefault(t => typeof(Form).IsAssignableFrom(t) && !t.IsAbstract);

        if (formType is null)
        {
            return (null, "No 'Public Class Form1' found in your code.");
        }

        var context = new WinFormsRuntimeContext { OnStateChanged = onStateChanged };
        try
        {
            ExecutionGuard.Reset(maxLoopSteps);
            using var _ = context.Enter();

            var form = (Form)Activator.CreateInstance(formType)!;
            if (form.Controls.Count == 0)
            {
                formType.GetMethod("InitializeComponent", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.Invoke(form, null);
            }

            form.RaiseLoad();
            return (new VbRuntimeSession(form, context), null);
        }
        catch (TargetInvocationException tie) when (tie.InnerException is not null)
        {
            return (null, tie.InnerException.Message);
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }
}
