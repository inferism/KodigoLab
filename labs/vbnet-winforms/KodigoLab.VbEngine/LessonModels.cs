using System.Collections.Generic;

namespace KodigoLab.VbEngine;

public enum TestStepKind
{
    SetText,
    SelectItem,
    Click
}

public sealed record TestStep(
    TestStepKind Kind,
    string ControlName,
    string Value = "");

public enum AssertionKind
{
    ControlTextContains,
    ControlTextNotEmpty,
    ControlVisible,
    ListBoxCountEquals,
    ListBoxItemContains,
    MessageBoxShown,
    NoMessageBoxShown
}

public sealed record BehaviorAssertion(
    AssertionKind Kind,
    string TargetControl,
    string ExpectedValue,
    string Description,
    int? ItemIndex = null);

public sealed record BehaviorTestCase(
    string Name,
    IReadOnlyList<TestStep> Steps,
    IReadOnlyList<BehaviorAssertion> Assertions);

public enum StructureRuleKind
{
    DefinesCustomClassAndInstantiates,
    DefinesEncapsulatedClass,
    DefinesInheritance,
    DefinesPolymorphismOverride,
    DefinesInterfaceAndImplements
}

public sealed record StructureRule(
    StructureRuleKind Kind,
    string Description);

public sealed record LessonDefinition(
    string Id,
    int WeekNumber,
    string WeekTitle,
    string Code,
    string Topic,
    string Title,
    string Prompt,
    string Hint,
    FormSpec Form,
    string StarterCode,
    IReadOnlyList<BehaviorTestCase> BehaviorTests,
    IReadOnlyList<StructureRule> StructureRules);

public sealed record GradeCheckResult(
    string Name,
    string Layer,
    bool Passed,
    string Detail);

public sealed record GradeReport(
    bool Compiled,
    bool AllPassed,
    IReadOnlyList<VbDiagnostic> Diagnostics,
    IReadOnlyList<GradeCheckResult> Checks,
    IReadOnlySet<string> ExercisedControls,
    System.Reflection.Assembly? Assembly = null);
