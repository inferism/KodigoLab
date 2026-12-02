using System.Linq;
using KodigoLab.VbEngine;
using Microsoft.CodeAnalysis;
using Xunit;

namespace KodigoLab.VbEngine.Tests;

public class GraderEngineTests
{
    private static readonly IReadOnlyList<MetadataReference> Refs =
        VbReferenceManifest.LoadFromLocalRuntime();

    [Fact]
    public void AllSixControls_WorkTogetherInRuntimeSession()
    {
        var form = new FormSpec(
            "All Controls",
            [
                new ControlSpec("NameTextBox", ControlKind.TextBox, "", "Name"),
                new ControlSpec("RoleComboBox", ControlKind.ComboBox, "", "", ["Student", "Mentor"]),
                new ControlSpec("AddButton", ControlKind.Button, "Add"),
                new ControlSpec("RosterListBox", ControlKind.ListBox),
                new ControlSpec("SummaryLabel", ControlKind.Label, "0")
            ]);

        const string code = """
            Public Class Form1
                Private Sub AddButton_Click(sender As Object, e As EventArgs) Handles AddButton.Click
                    Dim entry As String = RoleComboBox.Text & ": " & NameTextBox.Text
                    RosterListBox.Items.Add(entry)
                    SummaryLabel.Text = "Count=" & RosterListBox.Items.Count
                    MsgBox("Added " & entry, , "Roster")
                End Sub
            End Class
            """;

        var compile = VbCompilerService.Compile(code, form, Refs);
        Assert.True(compile.Success, string.Join("\n", compile.Diagnostics.Select(d => $"{d.Id}: {d.Message}")));

        var (session, err) = VbCompilerService.CreateSession(compile.Assembly!);
        Assert.Null(err);
        Assert.NotNull(session);

        Assert.Null(session!.SetText("NameTextBox", "Paolo"));
        Assert.Null(session.SelectItem("RoleComboBox", "Mentor"));
        Assert.Null(session.ClickButton("AddButton"));

        var list = session.GetControl<System.Windows.Forms.ListBox>("RosterListBox");
        var label = session.GetControl<System.Windows.Forms.Label>("SummaryLabel");
        Assert.Equal(1, list?.Items.Count);
        Assert.Equal("Mentor: Paolo", list?.Items[0]?.ToString());
        Assert.Equal("Count=1", label?.Text);
        Assert.Single(session.Context.CapturedMessages);
        Assert.Equal("Added Mentor: Paolo", session.Context.CapturedMessages[0].Text);
    }

    [Fact]
    public void StructureCheck_RejectsHardcodedBypassOnEncapsulation()
    {
        var lesson = new LessonDefinition(
            Id: "encap-test",
            WeekNumber: 2,
            WeekTitle: "OOP Pillars",
            Code: "2.2",
            Topic: "Encapsulation",
            Title: "BankAccount",
            Prompt: "Protect balance.",
            Hint: "Use Private balance.",
            Form: new FormSpec("Teller", [
                new ControlSpec("AmountTextBox", ControlKind.TextBox),
                new ControlSpec("DepositButton", ControlKind.Button, "Deposit"),
                new ControlSpec("BalanceLabel", ControlKind.Label, "0")
            ]),
            StarterCode: "",
            BehaviorTests: [
                new BehaviorTestCase(
                    "Deposits 100",
                    [
                        new TestStep(TestStepKind.SetText, "AmountTextBox", "100"),
                        new TestStep(TestStepKind.Click, "DepositButton")
                    ],
                    [new BehaviorAssertion(AssertionKind.ControlTextContains, "BalanceLabel", "100", "Should show 100")])
            ],
            StructureRules: [
                new StructureRule(StructureRuleKind.DefinesEncapsulatedClass, "Define a class with a Private field and Public method/property.")
            ]);

        // Cheat: updates label directly without creating an encapsulated class
        const string cheatCode = """
            Public Class Form1
                Private Sub DepositButton_Click(sender As Object, e As EventArgs) Handles DepositButton.Click
                    BalanceLabel.Text = "Balance: " & AmountTextBox.Text
                End Sub
            End Class
            """;

        var report = GraderService.Grade(lesson, cheatCode, Refs);
        Assert.True(report.Compiled);
        Assert.False(report.AllPassed);
        Assert.True(report.Checks.First(c => c.Layer == "Behavior").Passed);
        Assert.False(report.Checks.First(c => c.Layer == "Structure").Passed);
    }
}
