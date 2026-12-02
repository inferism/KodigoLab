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
    string Placeholder = "",
    IReadOnlyList<string>? InitialItems = null,
    bool InitialVisible = true);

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
            sb.AppendLine($"    Friend WithEvents {ctrl.Name} As {GetControlTypeName(ctrl.Kind)}");
        }

        sb.AppendLine();
        sb.AppendLine("    Public Sub InitializeComponent()");
        sb.AppendLine($"        Me.Text = \"{EscapeVbString(spec.Title)}\"");

        foreach (var ctrl in spec.Controls)
        {
            var typeName = GetControlTypeName(ctrl.Kind);
            if (ctrl.Kind == ControlKind.TextBox && !string.IsNullOrEmpty(ctrl.Placeholder))
            {
                sb.AppendLine($"        Me.{ctrl.Name} = New {typeName}() With {{.Name = \"{EscapeVbString(ctrl.Name)}\", .Text = \"{EscapeVbString(ctrl.Text)}\", .PlaceholderText = \"{EscapeVbString(ctrl.Placeholder)}\"}}");
            }
            else
            {
                sb.AppendLine($"        Me.{ctrl.Name} = New {typeName}() With {{.Name = \"{EscapeVbString(ctrl.Name)}\", .Text = \"{EscapeVbString(ctrl.Text)}\"}}");
            }

            if (ctrl.InitialItems is { Count: > 0 })
            {
                foreach (var item in ctrl.InitialItems)
                {
                    sb.AppendLine($"        Me.{ctrl.Name}.Items.Add(\"{EscapeVbString(item)}\")");
                }
                if (ctrl.Kind == ControlKind.ComboBox)
                {
                    sb.AppendLine($"        Me.{ctrl.Name}.SelectedIndex = 0");
                }
            }

            if (!ctrl.InitialVisible)
            {
                sb.AppendLine($"        Me.{ctrl.Name}.Visible = False");
            }

            sb.AppendLine($"        Me.Controls.Add(Me.{ctrl.Name})");
        }

        sb.AppendLine("    End Sub");
        sb.AppendLine();
        sb.AppendLine("    Protected Overloads Function MsgBox(prompt As Object, Optional buttons As Object = Nothing, Optional title As Object = Nothing) As System.Windows.Forms.DialogResult");
        sb.AppendLine("        Dim caption As String = If(title Is Nothing, \"MessageBox\", System.Convert.ToString(title))");
        sb.AppendLine("        Return System.Windows.Forms.MessageBox.Show(System.Convert.ToString(prompt), caption)");
        sb.AppendLine("    End Function");
        sb.AppendLine("End Class");
        return sb.ToString();
    }

    private static string GetControlTypeName(ControlKind kind) => kind switch
    {
        ControlKind.Label => "System.Windows.Forms.Label",
        ControlKind.Button => "System.Windows.Forms.Button",
        ControlKind.TextBox => "System.Windows.Forms.TextBox",
        ControlKind.ListBox => "System.Windows.Forms.ListBox",
        ControlKind.ComboBox => "System.Windows.Forms.ComboBox",
        _ => "System.Windows.Forms.Control"
    };

    private static string EscapeVbString(string value) =>
        (value ?? string.Empty).Replace("\"", "\"\"");
}
