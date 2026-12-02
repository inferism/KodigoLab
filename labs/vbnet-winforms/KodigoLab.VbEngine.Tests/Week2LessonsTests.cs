using System.Linq;
using KodigoLab.VbEngine;
using Microsoft.CodeAnalysis;
using Xunit;

namespace KodigoLab.VbEngine.Tests;

public class Week2LessonsTests
{
    private static readonly IReadOnlyList<MetadataReference> Refs =
        VbReferenceManifest.LoadFromLocalRuntime();

    [Fact]
    public void Lesson2_1_ClassesAndObjects_PassesValidAndRejectsCheat()
    {
        var lesson = LessonCatalog.All.Single(l => l.Id == "week2-classes");

        const string valid = """
            Public Class Person
                Public Name As String
                Public Age As Integer
            End Class

            Public Class Form1
                Private Sub CreateButton_Click(sender As Object, e As EventArgs) Handles CreateButton.Click
                    Dim p As New Person()
                    p.Name = NameTextBox.Text
                    p.Age = Val(AgeTextBox.Text)
                    OutputLabel.Text = p.Name & " (" & p.Age & ")"
                End Sub
            End Class
            """;

        const string cheat = """
            Public Class Form1
                Private Sub CreateButton_Click(sender As Object, e As EventArgs) Handles CreateButton.Click
                    OutputLabel.Text = NameTextBox.Text & " (" & AgeTextBox.Text & ")"
                End Sub
            End Class
            """;

        var ok = GraderService.Grade(lesson, valid, Refs);
        Assert.True(ok.AllPassed, string.Join("; ", ok.Checks.Select(c => $"{c.Name}: {c.Passed} ({c.Detail})")));

        var bad = GraderService.Grade(lesson, cheat, Refs);
        Assert.True(bad.Compiled);
        Assert.False(bad.AllPassed);
        Assert.False(bad.Checks.First(c => c.Layer == "Structure").Passed);
    }

    [Fact]
    public void Lesson2_2_Encapsulation_PassesValidAndRejectsCheat()
    {
        var lesson = LessonCatalog.All.Single(l => l.Id == "week2-encapsulation");

        const string valid = """
            Public Class BankAccount
                Private _balance As Decimal = 0

                Public Function Deposit(amount As Decimal) As Boolean
                    If amount <= 0 Then Return False
                    _balance += amount
                    Return True
                End Function

                Public Function Withdraw(amount As Decimal) As Boolean
                    If amount <= 0 OrElse amount > _balance Then Return False
                    _balance -= amount
                    Return True
                End Function

                Public Function GetBalance() As Decimal
                    Return _balance
                End Function
            End Class

            Public Class Form1
                Private account As New BankAccount()

                Private Sub ShowMenu()
                    DepositMenuButton.Visible = True
                    WithdrawMenuButton.Visible = True
                    CheckBalanceButton.Visible = True
                    AmountTextBox.Visible = False
                    ConfirmDepositButton.Visible = False
                    ConfirmWithdrawButton.Visible = False
                    BalanceLabel.Visible = False
                    BackButton.Visible = False
                End Sub

                Private Sub DepositMenuButton_Click(sender As Object, e As EventArgs) Handles DepositMenuButton.Click
                    DepositMenuButton.Visible = False
                    WithdrawMenuButton.Visible = False
                    CheckBalanceButton.Visible = False
                    AmountTextBox.Clear()
                    AmountTextBox.Visible = True
                    ConfirmDepositButton.Visible = True
                    BackButton.Visible = True
                End Sub

                Private Sub WithdrawMenuButton_Click(sender As Object, e As EventArgs) Handles WithdrawMenuButton.Click
                    DepositMenuButton.Visible = False
                    WithdrawMenuButton.Visible = False
                    CheckBalanceButton.Visible = False
                    AmountTextBox.Clear()
                    AmountTextBox.Visible = True
                    ConfirmWithdrawButton.Visible = True
                    BackButton.Visible = True
                End Sub

                Private Sub CheckBalanceButton_Click(sender As Object, e As EventArgs) Handles CheckBalanceButton.Click
                    DepositMenuButton.Visible = False
                    WithdrawMenuButton.Visible = False
                    CheckBalanceButton.Visible = False
                    BalanceLabel.Visible = True
                    BackButton.Visible = True
                    BalanceLabel.Text = "Balance: " & account.GetBalance()
                End Sub

                Private Sub BackButton_Click(sender As Object, e As EventArgs) Handles BackButton.Click
                    ShowMenu()
                End Sub

                Private Sub ConfirmDepositButton_Click(sender As Object, e As EventArgs) Handles ConfirmDepositButton.Click
                    Dim amount As Decimal = Val(AmountTextBox.Text)
                    If Not account.Deposit(amount) Then
                        MessageBox.Show("Amount must be greater than 0.")
                        Return
                    End If
                    BalanceLabel.Text = "Balance: " & account.GetBalance()
                End Sub

                Private Sub ConfirmWithdrawButton_Click(sender As Object, e As EventArgs) Handles ConfirmWithdrawButton.Click
                    Dim amount As Decimal = Val(AmountTextBox.Text)
                    If Not account.Withdraw(amount) Then
                        MessageBox.Show("Insufficient balance or invalid amount.")
                        Return
                    End If
                    BalanceLabel.Text = "Balance: " & account.GetBalance()
                End Sub
            End Class
            """;

        const string cheat = """
            Public Class Form1
                Private runningTotal As Decimal = 0

                Private Sub ShowMenu()
                    DepositMenuButton.Visible = True
                    WithdrawMenuButton.Visible = True
                    CheckBalanceButton.Visible = True
                    AmountTextBox.Visible = False
                    ConfirmDepositButton.Visible = False
                    ConfirmWithdrawButton.Visible = False
                    BalanceLabel.Visible = False
                    BackButton.Visible = False
                End Sub

                Private Sub DepositMenuButton_Click(sender As Object, e As EventArgs) Handles DepositMenuButton.Click
                    DepositMenuButton.Visible = False
                    WithdrawMenuButton.Visible = False
                    CheckBalanceButton.Visible = False
                    AmountTextBox.Visible = True
                    ConfirmDepositButton.Visible = True
                    BackButton.Visible = True
                End Sub

                Private Sub WithdrawMenuButton_Click(sender As Object, e As EventArgs) Handles WithdrawMenuButton.Click
                    DepositMenuButton.Visible = False
                    WithdrawMenuButton.Visible = False
                    CheckBalanceButton.Visible = False
                    AmountTextBox.Visible = True
                    ConfirmWithdrawButton.Visible = True
                    BackButton.Visible = True
                End Sub

                Private Sub CheckBalanceButton_Click(sender As Object, e As EventArgs) Handles CheckBalanceButton.Click
                    DepositMenuButton.Visible = False
                    WithdrawMenuButton.Visible = False
                    CheckBalanceButton.Visible = False
                    BalanceLabel.Visible = True
                    BackButton.Visible = True
                    BalanceLabel.Text = "Balance: " & runningTotal
                End Sub

                Private Sub BackButton_Click(sender As Object, e As EventArgs) Handles BackButton.Click
                    ShowMenu()
                End Sub

                Private Sub ConfirmDepositButton_Click(sender As Object, e As EventArgs) Handles ConfirmDepositButton.Click
                    Dim amount As Decimal = Val(AmountTextBox.Text)
                    If amount <= 0 Then
                        MessageBox.Show("Invalid")
                        Return
                    End If
                    runningTotal += amount
                    BalanceLabel.Text = "Balance: " & runningTotal
                End Sub

                Private Sub ConfirmWithdrawButton_Click(sender As Object, e As EventArgs) Handles ConfirmWithdrawButton.Click
                    Dim amount As Decimal = Val(AmountTextBox.Text)
                    If amount <= 0 OrElse amount > runningTotal Then
                        MessageBox.Show("Invalid")
                        Return
                    End If
                    runningTotal -= amount
                    BalanceLabel.Text = "Balance: " & runningTotal
                End Sub
            End Class
            """;

        var ok = GraderService.Grade(lesson, valid, Refs);
        Assert.True(ok.AllPassed, string.Join("; ", ok.Checks.Select(c => $"{c.Name}: {c.Passed} ({c.Detail})")));

        var bad = GraderService.Grade(lesson, cheat, Refs);
        Assert.True(bad.Compiled);
        Assert.False(bad.AllPassed);
        Assert.False(bad.Checks.First(c => c.Layer == "Structure").Passed);
    }

    [Fact]
    public void Lesson2_3_Inheritance_PassesValidAndRejectsCheat()
    {
        var lesson = LessonCatalog.All.Single(l => l.Id == "week2-inheritance");

        const string valid = """
            Public Class Animal
                Public Overridable Function Speak() As String
                    Return "Animal sound"
                End Function
            End Class

            Public Class Dog
                Inherits Animal
                Public Overrides Function Speak() As String
                    Return "Dog barks"
                End Function
            End Class

            Public Class Cat
                Inherits Animal
                Public Overrides Function Speak() As String
                    Return "Cat meows"
                End Function
            End Class

            Public Class Form1
                Private Sub SpeakButton_Click(sender As Object, e As EventArgs) Handles SpeakButton.Click
                    If AnimalComboBox.Text = "Cat" Then
                        Dim c As New Cat()
                        OutputLabel.Text = c.Speak()
                    Else
                        Dim d As New Dog()
                        OutputLabel.Text = d.Speak()
                    End If
                End Sub
            End Class
            """;

        const string cheat = """
            Public Class Form1
                Private Sub SpeakButton_Click(sender As Object, e As EventArgs) Handles SpeakButton.Click
                    If AnimalComboBox.Text = "Cat" Then
                        OutputLabel.Text = "Cat meows"
                    Else
                        OutputLabel.Text = "Dog barks"
                    End If
                End Sub
            End Class
            """;

        var ok = GraderService.Grade(lesson, valid, Refs);
        Assert.True(ok.AllPassed, string.Join("; ", ok.Checks.Select(c => $"{c.Name}: {c.Passed} ({c.Detail})")));

        var bad = GraderService.Grade(lesson, cheat, Refs);
        Assert.True(bad.Compiled);
        Assert.False(bad.AllPassed);
        Assert.False(bad.Checks.First(c => c.Layer == "Structure").Passed);
    }

    [Fact]
    public void Lesson2_4_Polymorphism_PassesValidAndRejectsCheat()
    {
        var lesson = LessonCatalog.All.Single(l => l.Id == "week2-polymorphism");

        const string valid = """
            Public Class Animal
                Public Overridable Function Speak() As String
                    Return "..."
                End Function
            End Class

            Public Class Dog
                Inherits Animal
                Public Overrides Function Speak() As String
                    Return "Dog barks"
                End Function
            End Class

            Public Class Cat
                Inherits Animal
                Public Overrides Function Speak() As String
                    Return "Cat meows"
                End Function
            End Class

            Public Class Form1
                Private choir As New List(Of Animal)()

                Private Sub AddDogButton_Click(sender As Object, e As EventArgs) Handles AddDogButton.Click
                    choir.Add(New Dog())
                End Sub

                Private Sub AddCatButton_Click(sender As Object, e As EventArgs) Handles AddCatButton.Click
                    choir.Add(New Cat())
                End Sub

                Private Sub SpeakAllButton_Click(sender As Object, e As EventArgs) Handles SpeakAllButton.Click
                    LogListBox.Items.Clear()
                    For Each a As Animal In choir
                        LogListBox.Items.Add(a.Speak())
                    Next
                End Sub
            End Class
            """;

        const string cheat = """
            Public Class Form1
                Private sounds As New List(Of String)()

                Private Sub AddDogButton_Click(sender As Object, e As EventArgs) Handles AddDogButton.Click
                    sounds.Add("Dog barks")
                End Sub

                Private Sub AddCatButton_Click(sender As Object, e As EventArgs) Handles AddCatButton.Click
                    sounds.Add("Cat meows")
                End Sub

                Private Sub SpeakAllButton_Click(sender As Object, e As EventArgs) Handles SpeakAllButton.Click
                    LogListBox.Items.Clear()
                    For Each s As String In sounds
                        LogListBox.Items.Add(s)
                    Next
                End Sub
            End Class
            """;

        var ok = GraderService.Grade(lesson, valid, Refs);
        Assert.True(ok.AllPassed, string.Join("; ", ok.Checks.Select(c => $"{c.Name}: {c.Passed} ({c.Detail})")));

        var bad = GraderService.Grade(lesson, cheat, Refs);
        Assert.True(bad.Compiled);
        Assert.False(bad.AllPassed);
        Assert.False(bad.Checks.First(c => c.Layer == "Structure").Passed);
    }

    [Fact]
    public void Lesson2_5_Interfaces_PassesValidAndRejectsCheat()
    {
        var lesson = LessonCatalog.All.Single(l => l.Id == "week2-interfaces");

        const string valid = """
            Public Interface IPrintable
                Function FormatPrint(title As String) As String
            End Interface

            Public Class Document
                Implements IPrintable
                Public Function FormatPrint(title As String) As String Implements IPrintable.FormatPrint
                    Return "[DOC] " & title
                End Function
            End Class

            Public Class Receipt
                Implements IPrintable
                Public Function FormatPrint(title As String) As String Implements IPrintable.FormatPrint
                    Return "[RECEIPT] " & title
                End Function
            End Class

            Public Class Form1
                Private Sub PrintDocButton_Click(sender As Object, e As EventArgs) Handles PrintDocButton.Click
                    Dim p As IPrintable = New Document()
                    QueueListBox.Items.Add(p.FormatPrint(DocTextBox.Text))
                End Sub

                Private Sub PrintReceiptButton_Click(sender As Object, e As EventArgs) Handles PrintReceiptButton.Click
                    Dim p As IPrintable = New Receipt()
                    QueueListBox.Items.Add(p.FormatPrint(DocTextBox.Text))
                End Sub
            End Class
            """;

        const string cheat = """
            Public Class Form1
                Private Sub PrintDocButton_Click(sender As Object, e As EventArgs) Handles PrintDocButton.Click
                    QueueListBox.Items.Add("[DOC] " & DocTextBox.Text)
                End Sub

                Private Sub PrintReceiptButton_Click(sender As Object, e As EventArgs) Handles PrintReceiptButton.Click
                    QueueListBox.Items.Add("[RECEIPT] " & DocTextBox.Text)
                End Sub
            End Class
            """;

        var ok = GraderService.Grade(lesson, valid, Refs);
        Assert.True(ok.AllPassed, string.Join("; ", ok.Checks.Select(c => $"{c.Name}: {c.Passed} ({c.Detail})")));

        var bad = GraderService.Grade(lesson, cheat, Refs);
        Assert.True(bad.Compiled);
        Assert.False(bad.AllPassed);
        Assert.False(bad.Checks.First(c => c.Layer == "Structure").Passed);
    }
}
