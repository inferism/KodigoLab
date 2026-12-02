using System.Collections.Generic;

namespace KodigoLab.VbEngine;

public static class LessonCatalog
{
    public static IReadOnlyList<LessonDefinition> All { get; } =
    [
        // 2.1 Classes & Objects
        new(
            Id: "week2-classes",
            WeekNumber: 2,
            WeekTitle: "OOP Pillars",
            Code: "2.1",
            Topic: "Classes & Objects",
            Title: "Classes & Objects",
            Prompt: "Define a Person class with Public Name (String) and Age (Integer) fields. When CreateButton is clicked, instantiate a New Person from NameTextBox and AgeTextBox and display their name and age in OutputLabel.",
            Hint: "Declare Public Class Person outside Form1, then inside CreateButton_Click do: Dim p As New Person() : p.Name = NameTextBox.Text : p.Age = Val(AgeTextBox.Text) and format OutputLabel.Text.",
            Form: new FormSpec(
                "Form1 — Person Profile Card",
                [
                    new ControlSpec("NameTextBox", ControlKind.TextBox, "", "Enter name (e.g. Alice)"),
                    new ControlSpec("AgeTextBox", ControlKind.TextBox, "", "Enter age (e.g. 20)"),
                    new ControlSpec("CreateButton", ControlKind.Button, "Create Person"),
                    new ControlSpec("OutputLabel", ControlKind.Label, "No person created yet.")
                ]),
            StarterCode: """
                Public Class Person
                    ' TODO: Add Public Name As String and Public Age As Integer
                End Class

                Public Class Form1
                    Private Sub CreateButton_Click(sender As Object, e As EventArgs) Handles CreateButton.Click
                        ' TODO: Instantiate New Person, set Name & Age, and show both in OutputLabel.Text
                    End Sub
                End Class
                """,
            BehaviorTests:
            [
                new BehaviorTestCase(
                    "Creates Alice (30) and shows name + age",
                    [
                        new TestStep(TestStepKind.SetText, "NameTextBox", "Alice"),
                        new TestStep(TestStepKind.SetText, "AgeTextBox", "30"),
                        new TestStep(TestStepKind.Click, "CreateButton")
                    ],
                    [
                        new BehaviorAssertion(AssertionKind.ControlTextContains, "OutputLabel", "Alice", "OutputLabel should display the person's name 'Alice'"),
                        new BehaviorAssertion(AssertionKind.ControlTextContains, "OutputLabel", "30", "OutputLabel should display the person's age '30'")
                    ]),
                new BehaviorTestCase(
                    "Creates Bob (21) dynamically from inputs",
                    [
                        new TestStep(TestStepKind.SetText, "NameTextBox", "Bob"),
                        new TestStep(TestStepKind.SetText, "AgeTextBox", "21"),
                        new TestStep(TestStepKind.Click, "CreateButton")
                    ],
                    [
                        new BehaviorAssertion(AssertionKind.ControlTextContains, "OutputLabel", "Bob", "OutputLabel should display 'Bob'"),
                        new BehaviorAssertion(AssertionKind.ControlTextContains, "OutputLabel", "21", "OutputLabel should display '21'")
                    ])
            ],
            StructureRules:
            [
                new StructureRule(StructureRuleKind.DefinesCustomClassAndInstantiates, "Defines a custom Class and instantiates it with New.")
            ]),

        // 2.2 Encapsulation
        new(
            Id: "week2-encapsulation",
            WeekNumber: 2,
            WeekTitle: "OOP Pillars",
            Code: "2.2",
            Topic: "Encapsulation",
            Title: "Encapsulation",
            Prompt: "Build a BankAccount class with a Private balance field plus Public Deposit, Withdraw, and GetBalance methods. The ATM menu already switches between Deposit, Withdraw, and Check Balance views—wire ConfirmDepositButton, ConfirmWithdrawButton, and CheckBalanceButton. Show a MessageBox if an amount is <= 0 or exceeds the balance.",
            Hint: "Keep Private _balance As Decimal = 0 inside BankAccount. In Deposit, only add when amount > 0. In Withdraw, only subtract when amount > 0 AndAlso amount <= _balance (return Boolean or check before withdrawing).",
            Form: new FormSpec(
                "Form1 — Bank Teller ATM",
                [
                    new ControlSpec("DepositMenuButton", ControlKind.Button, "Deposit"),
                    new ControlSpec("WithdrawMenuButton", ControlKind.Button, "Withdraw"),
                    new ControlSpec("CheckBalanceButton", ControlKind.Button, "Check Balance"),
                    new ControlSpec("AmountTextBox", ControlKind.TextBox, "", "Enter amount", InitialVisible: false),
                    new ControlSpec("ConfirmDepositButton", ControlKind.Button, "Confirm Deposit", InitialVisible: false),
                    new ControlSpec("ConfirmWithdrawButton", ControlKind.Button, "Confirm Withdraw", InitialVisible: false),
                    new ControlSpec("BalanceLabel", ControlKind.Label, "Balance: 0", InitialVisible: false),
                    new ControlSpec("BackButton", ControlKind.Button, "← Back to Menu", InitialVisible: false)
                ]),
            StarterCode: """
                Public Class BankAccount
                    ' TODO: Add Private _balance As Decimal = 0
                    ' TODO: Add Public Deposit(amount), Withdraw(amount), and GetBalance()
                End Class

                Public Class Form1
                    Private account As New BankAccount()

                    ' --- ATM View Switching (already wired for you) ---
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
                        ' TODO: Display account.GetBalance() in BalanceLabel.Text
                    End Sub

                    Private Sub BackButton_Click(sender As Object, e As EventArgs) Handles BackButton.Click
                        ShowMenu()
                    End Sub

                    ' --- Your Encapsulation Logic ---
                    Private Sub ConfirmDepositButton_Click(sender As Object, e As EventArgs) Handles ConfirmDepositButton.Click
                        Dim amount As Decimal = Val(AmountTextBox.Text)
                        ' TODO: If amount <= 0 show MessageBox, else deposit via account and update BalanceLabel.Text
                    End Sub

                    Private Sub ConfirmWithdrawButton_Click(sender As Object, e As EventArgs) Handles ConfirmWithdrawButton.Click
                        Dim amount As Decimal = Val(AmountTextBox.Text)
                        ' TODO: If amount <= 0 or > balance show MessageBox, else withdraw via account and update BalanceLabel.Text
                    End Sub
                End Class
                """,
            BehaviorTests:
            [
                new BehaviorTestCase(
                    "Deposit flow hides other menu options and updates balance",
                    [
                        new TestStep(TestStepKind.Click, "DepositMenuButton"),
                        new TestStep(TestStepKind.SetText, "AmountTextBox", "300"),
                        new TestStep(TestStepKind.Click, "ConfirmDepositButton"),
                        new TestStep(TestStepKind.Click, "BackButton"),
                        new TestStep(TestStepKind.Click, "CheckBalanceButton")
                    ],
                    [
                        new BehaviorAssertion(AssertionKind.NoMessageBoxShown, "", "", "Valid deposit should not show an error MessageBox"),
                        new BehaviorAssertion(AssertionKind.ControlVisible, "DepositMenuButton", "false", "Other menu options should be hidden in Check Balance view"),
                        new BehaviorAssertion(AssertionKind.ControlVisible, "BalanceLabel", "true", "BalanceLabel should be visible in Check Balance view"),
                        new BehaviorAssertion(AssertionKind.ControlTextContains, "BalanceLabel", "300", "BalanceLabel should show 300 after depositing 300")
                    ]),
                new BehaviorTestCase(
                    "Withdraw deducts valid amount and blocks overdraft",
                    [
                        new TestStep(TestStepKind.Click, "DepositMenuButton"),
                        new TestStep(TestStepKind.SetText, "AmountTextBox", "200"),
                        new TestStep(TestStepKind.Click, "ConfirmDepositButton"),
                        new TestStep(TestStepKind.Click, "BackButton"),
                        new TestStep(TestStepKind.Click, "WithdrawMenuButton"),
                        new TestStep(TestStepKind.SetText, "AmountTextBox", "80"),
                        new TestStep(TestStepKind.Click, "ConfirmWithdrawButton"),
                        new TestStep(TestStepKind.SetText, "AmountTextBox", "500"),
                        new TestStep(TestStepKind.Click, "ConfirmWithdrawButton"),
                        new TestStep(TestStepKind.Click, "BackButton"),
                        new TestStep(TestStepKind.Click, "CheckBalanceButton")
                    ],
                    [
                        new BehaviorAssertion(AssertionKind.MessageBoxShown, "", "", "Overdraft withdrawal should trigger a MessageBox warning"),
                        new BehaviorAssertion(AssertionKind.ControlTextContains, "BalanceLabel", "120", "Balance should be 120 after depositing 200 and withdrawing 80")
                    ]),
                new BehaviorTestCase(
                    "Rejects non-positive deposit with MessageBox",
                    [
                        new TestStep(TestStepKind.Click, "DepositMenuButton"),
                        new TestStep(TestStepKind.SetText, "AmountTextBox", "-50"),
                        new TestStep(TestStepKind.Click, "ConfirmDepositButton"),
                        new TestStep(TestStepKind.Click, "BackButton"),
                        new TestStep(TestStepKind.Click, "CheckBalanceButton")
                    ],
                    [
                        new BehaviorAssertion(AssertionKind.MessageBoxShown, "", "", "Negative deposit should trigger a MessageBox warning"),
                        new BehaviorAssertion(AssertionKind.ControlTextContains, "BalanceLabel", "0", "Balance should remain 0 after invalid deposit")
                    ])
            ],
            StructureRules:
            [
                new StructureRule(StructureRuleKind.DefinesEncapsulatedClass, "Defines a custom Class with a Private field and Public accessor/method.")
            ]),

        // 2.3 Inheritance
        new(
            Id: "week2-inheritance",
            WeekNumber: 2,
            WeekTitle: "OOP Pillars",
            Code: "2.3",
            Topic: "Inheritance",
            Title: "Inheritance",
            Prompt: "Create an Animal base class and Dog / Cat subclasses using Inherits Animal. When SpeakButton is clicked, instantiate the subclass chosen in AnimalComboBox (\"Dog\" or \"Cat\") and show its sound (\"bark\" or \"meow\") in OutputLabel.",
            Hint: "Define Public Overridable Function Speak() As String on Animal, then use Inherits Animal and Overrides Function Speak() on Dog and Cat.",
            Form: new FormSpec(
                "Form1 — Animal Shelter",
                [
                    new ControlSpec("AnimalComboBox", ControlKind.ComboBox, "", "", ["Dog", "Cat"]),
                    new ControlSpec("SpeakButton", ControlKind.Button, "Speak"),
                    new ControlSpec("OutputLabel", ControlKind.Label, "Select an animal and click Speak.")
                ]),
            StarterCode: """
                Public Class Animal
                    Public Overridable Function Speak() As String
                        Return "Animal sound"
                    End Function
                End Class

                ' TODO: Add Dog and Cat classes using Inherits Animal

                Public Class Form1
                    Private Sub SpeakButton_Click(sender As Object, e As EventArgs) Handles SpeakButton.Click
                        ' TODO: Check AnimalComboBox.Text and set OutputLabel.Text using Dog or Cat
                    End Sub
                End Class
                """,
            BehaviorTests:
            [
                new BehaviorTestCase(
                    "Dog speaks with bark",
                    [
                        new TestStep(TestStepKind.SelectItem, "AnimalComboBox", "Dog"),
                        new TestStep(TestStepKind.Click, "SpeakButton")
                    ],
                    [
                        new BehaviorAssertion(AssertionKind.ControlTextContains, "OutputLabel", "bark", "Dog selection should output 'bark' in OutputLabel")
                    ]),
                new BehaviorTestCase(
                    "Cat speaks with meow",
                    [
                        new TestStep(TestStepKind.SelectItem, "AnimalComboBox", "Cat"),
                        new TestStep(TestStepKind.Click, "SpeakButton")
                    ],
                    [
                        new BehaviorAssertion(AssertionKind.ControlTextContains, "OutputLabel", "meow", "Cat selection should output 'meow' in OutputLabel")
                    ])
            ],
            StructureRules:
            [
                new StructureRule(StructureRuleKind.DefinesInheritance, "Defines a derived Class inheriting from a custom base Class via Inherits.")
            ]),

        // 2.4 Polymorphism
        new(
            Id: "week2-polymorphism",
            WeekNumber: 2,
            WeekTitle: "OOP Pillars",
            Code: "2.4",
            Topic: "Polymorphism",
            Title: "Polymorphism",
            Prompt: "Store added animals in a List(Of Animal). Clicking AddDogButton adds New Dog(), AddCatButton adds New Cat(), and SpeakAllButton loops through the List(Of Animal) calling the Overridable/Overrides Speak() method and appends each sound (\"bark\" / \"meow\") into LogListBox.",
            Hint: "Declare Private choir As New List(Of Animal)() inside Form1. In SpeakAllButton_Click, clear LogListBox.Items and loop: For Each a As Animal In choir : LogListBox.Items.Add(a.Speak()) : Next.",
            Form: new FormSpec(
                "Form1 — Animal Choir",
                [
                    new ControlSpec("AddDogButton", ControlKind.Button, "Add Dog"),
                    new ControlSpec("AddCatButton", ControlKind.Button, "Add Cat"),
                    new ControlSpec("SpeakAllButton", ControlKind.Button, "Speak All"),
                    new ControlSpec("LogListBox", ControlKind.ListBox)
                ]),
            StarterCode: """
                Public Class Animal
                    Public Overridable Function Speak() As String
                        Return "..."
                    End Function
                End Class

                Public Class Dog
                    Inherits Animal
                    ' TODO: Override Speak() to return "Dog barks"
                End Class

                Public Class Cat
                    Inherits Animal
                    ' TODO: Override Speak() to return "Cat meows"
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
                        ' TODO: Clear LogListBox.Items and add a.Speak() for each Animal in choir
                    End Sub
                End Class
                """,
            BehaviorTests:
            [
                new BehaviorTestCase(
                    "Polymorphic SpeakAll logs each animal in order",
                    [
                        new TestStep(TestStepKind.Click, "AddDogButton"),
                        new TestStep(TestStepKind.Click, "AddCatButton"),
                        new TestStep(TestStepKind.Click, "SpeakAllButton")
                    ],
                    [
                        new BehaviorAssertion(AssertionKind.ListBoxCountEquals, "LogListBox", "2", "LogListBox should contain 2 lines after adding Dog and Cat"),
                        new BehaviorAssertion(AssertionKind.ListBoxItemContains, "LogListBox", "bark", "First animal in choir should bark", ItemIndex: 0),
                        new BehaviorAssertion(AssertionKind.ListBoxItemContains, "LogListBox", "meow", "Second animal in choir should meow", ItemIndex: 1)
                    ])
            ],
            StructureRules:
            [
                new StructureRule(StructureRuleKind.DefinesPolymorphismOverride, "Uses Overridable + Overrides and references objects through the base class type.")
            ]),

        // 2.5 Interfaces
        new(
            Id: "week2-interfaces",
            WeekNumber: 2,
            WeekTitle: "OOP Pillars",
            Code: "2.5",
            Topic: "Interfaces",
            Title: "Interfaces",
            Prompt: "Define Public Interface IPrintable with Function FormatPrint(title As String) As String (or Sub Print()). Implement IPrintable on two classes (Document and Receipt). Clicking PrintDocButton or PrintReceiptButton prints the title from DocTextBox into QueueListBox.",
            Hint: "Use Public Interface IPrintable, then Public Class Document : Implements IPrintable and Public Function FormatPrint(title As String) As String Implements IPrintable.FormatPrint.",
            Form: new FormSpec(
                "Form1 — Print Queue",
                [
                    new ControlSpec("DocTextBox", ControlKind.TextBox, "", "Enter document or order name"),
                    new ControlSpec("PrintDocButton", ControlKind.Button, "Print Document"),
                    new ControlSpec("PrintReceiptButton", ControlKind.Button, "Print Receipt"),
                    new ControlSpec("QueueListBox", ControlKind.ListBox)
                ]),
            StarterCode: """
                Public Interface IPrintable
                    Function FormatPrint(title As String) As String
                End Interface

                ' TODO: Create Document and Receipt classes that Implements IPrintable

                Public Class Form1
                    Private Sub PrintDocButton_Click(sender As Object, e As EventArgs) Handles PrintDocButton.Click
                        ' TODO: Use a Document (as IPrintable) and add its output to QueueListBox.Items
                    End Sub

                    Private Sub PrintReceiptButton_Click(sender As Object, e As EventArgs) Handles PrintReceiptButton.Click
                        ' TODO: Use a Receipt (as IPrintable) and add its output to QueueListBox.Items
                    End Sub
                End Class
                """,
            BehaviorTests:
            [
                new BehaviorTestCase(
                    "Prints both Document and Receipt items via IPrintable",
                    [
                        new TestStep(TestStepKind.SetText, "DocTextBox", "Syllabus"),
                        new TestStep(TestStepKind.Click, "PrintDocButton"),
                        new TestStep(TestStepKind.SetText, "DocTextBox", "Order #7"),
                        new TestStep(TestStepKind.Click, "PrintReceiptButton")
                    ],
                    [
                        new BehaviorAssertion(AssertionKind.ListBoxCountEquals, "QueueListBox", "2", "QueueListBox should have 2 printed entries"),
                        new BehaviorAssertion(AssertionKind.ListBoxItemContains, "QueueListBox", "Syllabus", "First printed line should include 'Syllabus'", ItemIndex: 0),
                        new BehaviorAssertion(AssertionKind.ListBoxItemContains, "QueueListBox", "Order #7", "Second printed line should include 'Order #7'", ItemIndex: 1)
                    ])
            ],
            StructureRules:
            [
                new StructureRule(StructureRuleKind.DefinesInterfaceAndImplements, "Defines an Interface and implements it in a Class via Implements.")
            ])
    ];
}
