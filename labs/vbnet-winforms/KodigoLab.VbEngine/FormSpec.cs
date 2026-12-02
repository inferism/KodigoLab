using System.Collections.Generic;
using System.Text;

namespace KodigoLab.VbEngine;

public enum ControlKind
{
    Label,
    Button,
    TextBox,
    ListBox,
    ComboBox
}

public sealed record ControlSpec(
    string Name,
    ControlKind Kind,
    string Text = "",
    string Placeholder = "");

public sealed record FormSpec(
    string Title,
    IReadOnlyList<ControlSpec> Controls);

public static class DesignerCodeGenerator
{
    public static string Generate(FormSpec spec)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Partial Public Class Form1");
        sb.AppendLine("    Inherits System.Windows.Forms.Form");
        sb.AppendLine();

        foreach (var ctrl in spec.Controls)
        {
            var typeName = ctrl.Kind switch
            {
                ControlKind.Button => "System.Windows.Forms.Button",
                ControlKind.Label => "System.Windows.Forms.Label",
                _ => "System.Windows.Forms.Control"
            };
            sb.AppendLine($"    Friend WithEvents {ctrl.Name} As {typeName}");
        }

        sb.AppendLine();
        sb.AppendLine("    Public Sub InitializeComponent()");
        sb.AppendLine($"        Me.Text = \"{EscapeVbString(spec.Title)}\"");

        foreach (var ctrl in spec.Controls)
        {
            var typeName = ctrl.Kind switch
            {
                ControlKind.Button => "System.Windows.Forms.Button",
                ControlKind.Label => "System.Windows.Forms.Label",
                _ => "System.Windows.Forms.Control"
            };
            sb.AppendLine($"        Me.{ctrl.Name} = New {typeName}() With {{.Name = \"{EscapeVbString(ctrl.Name)}\", .Text = \"{EscapeVbString(ctrl.Text)}\"}}");
            sb.AppendLine($"        Me.Controls.Add(Me.{ctrl.Name})");
        }

        sb.AppendLine("    End Sub");
        sb.AppendLine("End Class");
        return sb.ToString();
    }

    private static string EscapeVbString(string value) =>
        (value ?? string.Empty).Replace("\"", "\"\"");
}
