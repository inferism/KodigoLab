using System.Windows.Forms;
using KodigoLab.VbEngine;
using Xunit;

namespace KodigoLab.VbEngine.Tests;

public class VbSpikeTests
{
    private static readonly FormSpec SpikeForm = new(
        "Form1 — Spike Bench",
        [
            new ControlSpec("LogButton", ControlKind.Button, "Log Message"),
            new ControlSpec("StatusLabel", ControlKind.Label, "Ready")
        ]);

    private static readonly IReadOnlyList<Microsoft.CodeAnalysis.MetadataReference> Refs =
        VbReferenceManifest.LoadFromLocalRuntime();

    [Fact]
    public void HandlesButtonClick_ShowsMessageBox_AndUpdatesLabel()
    {
        const string code = """
            Public Class Form1
                Private Sub LogButton_Click(sender As Object, e As EventArgs) Handles LogButton.Click
                    StatusLabel.Text = "Button clicked!"
                    MessageBox.Show("Hello from real VB.NET!")
                End Sub
            End Class
            """;

        var compile = VbCompilerService.Compile(code, SpikeForm, Refs);
        Assert.True(compile.Success, string.Join("\n", compile.Diagnostics.Select(d => $"{d.Id}: {d.Message}")));

        var (session, runtimeErr) = VbCompilerService.CreateSession(compile.Assembly!);
        Assert.Null(runtimeErr);
        Assert.NotNull(session);

        var clickErr = session!.ClickButton("LogButton");
        Assert.Null(clickErr);

        var label = session.GetControl<Label>("StatusLabel");
        Assert.Equal("Button clicked!", label?.Text);
        Assert.Single(session.Context.CapturedMessages);
        Assert.Equal("Hello from real VB.NET!", session.Context.CapturedMessages[0].Text);
    }

    [Fact]
    public void SyntaxError_ReportsExactUserLineNumber()
    {
        const string code = """
            Public Class Form1
                Private Sub LogButton_Click(sender As Object, e As EventArgs) Handles LogButton.Click
                    Dim x As Integer =
                End Sub
            End Class
            """;

        var compile = VbCompilerService.Compile(code, SpikeForm, Refs);
        Assert.False(compile.Success);
        Assert.Contains(compile.Diagnostics, d => d.FileName == "Form1.vb" && d.Line == 3 && d.Id.StartsWith("BC"));
    }

    [Fact]
    public void InfiniteLoop_IsStoppedByExecutionGuard()
    {
        const string code = """
            Public Class Form1
                Private Sub LogButton_Click(sender As Object, e As EventArgs) Handles LogButton.Click
                    While True
                    End While
                End Sub
            End Class
            """;

        var compile = VbCompilerService.Compile(code, SpikeForm, Refs);
        Assert.True(compile.Success, string.Join("\n", compile.Diagnostics.Select(d => $"{d.Id}: {d.Message}")));

        var (session, runtimeErr) = VbCompilerService.CreateSession(compile.Assembly!);
        Assert.Null(runtimeErr);

        var clickErr = session!.ClickButton("LogButton", maxLoopSteps: 500);
        Assert.NotNull(clickErr);
        Assert.Contains("infinite loop", clickErr, StringComparison.OrdinalIgnoreCase);
    }
}
