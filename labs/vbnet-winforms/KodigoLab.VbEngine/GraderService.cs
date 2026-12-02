using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.VisualBasic;
using Microsoft.CodeAnalysis.VisualBasic.Syntax;

namespace KodigoLab.VbEngine;

public static class GraderService
{
    public static GradeReport Grade(
        LessonDefinition lesson,
        string userCode,
        IEnumerable<MetadataReference> references)
    {
        var compile = VbCompilerService.Compile(userCode, lesson.Form, references);
        if (!compile.Success || compile.Assembly is null)
        {
            return new GradeReport(
                Compiled: false,
                AllPassed: false,
                Diagnostics: compile.Diagnostics,
                Checks: [],
                ExercisedControls: new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        var checks = new List<GradeCheckResult>();
        var exercisedControls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var test in lesson.BehaviorTests)
        {
            checks.Add(RunBehaviorTest(test, compile.Assembly, exercisedControls));
        }

        var userTree = compile.Compilation.SyntaxTrees.FirstOrDefault(t => t.FilePath == "Form1.vb");
        var semanticModel = userTree is not null ? compile.Compilation.GetSemanticModel(userTree) : null;

        foreach (var rule in lesson.StructureRules)
        {
            checks.Add(EvaluateStructureRule(rule, userTree, semanticModel, compile.Compilation));
        }

        var allPassed = checks.Count > 0 && checks.All(c => c.Passed);
        if (!allPassed)
        {
            exercisedControls.Clear();
        }

        return new GradeReport(
            Compiled: true,
            AllPassed: allPassed,
            Diagnostics: compile.Diagnostics,
            Checks: checks,
            ExercisedControls: exercisedControls,
            Assembly: compile.Assembly);
    }

    private static GradeCheckResult RunBehaviorTest(
        BehaviorTestCase test,
        System.Reflection.Assembly assembly,
        HashSet<string> exercisedControls)
    {
        var (session, initError) = VbCompilerService.CreateSession(assembly);
        if (session is null || !string.IsNullOrEmpty(initError))
        {
            return new GradeCheckResult(test.Name, "Behavior", false, initError ?? "Failed to initialize Form1.");
        }

        foreach (var step in test.Steps)
        {
            exercisedControls.Add(step.ControlName);
            var stepError = step.Kind switch
            {
                TestStepKind.SetText => session.SetText(step.ControlName, step.Value),
                TestStepKind.SelectItem => session.SelectItem(step.ControlName, step.Value),
                TestStepKind.Click => session.ClickButton(step.ControlName),
                _ => $"Unsupported test step: {step.Kind}"
            };

            if (!string.IsNullOrEmpty(stepError))
            {
                return new GradeCheckResult(test.Name, "Behavior", false, $"Runtime error on {step.ControlName}: {stepError}");
            }
        }

        foreach (var assertion in test.Assertions)
        {
            if (!string.IsNullOrEmpty(assertion.TargetControl))
            {
                exercisedControls.Add(assertion.TargetControl);
            }

            var (ok, failureDetail) = EvaluateAssertion(assertion, session);
            if (!ok)
            {
                return new GradeCheckResult(test.Name, "Behavior", false, failureDetail);
            }
        }

        return new GradeCheckResult(test.Name, "Behavior", true, "All form interactions and outputs matched.");
    }

    private static (bool Ok, string FailureDetail) EvaluateAssertion(BehaviorAssertion assertion, VbRuntimeSession session)
    {
        switch (assertion.Kind)
        {
            case AssertionKind.ControlTextContains:
            {
                var ctrl = session.GetControl<Control>(assertion.TargetControl);
                if (ctrl is null) return (false, $"Control '{assertion.TargetControl}' not found.");
                if (ctrl.Text.Contains(assertion.ExpectedValue, StringComparison.OrdinalIgnoreCase)) return (true, string.Empty);
                return (false, $"{assertion.Description} (got \"{ctrl.Text}\")");
            }
            case AssertionKind.ControlTextNotEmpty:
            {
                var ctrl = session.GetControl<Control>(assertion.TargetControl);
                if (ctrl is null) return (false, $"Control '{assertion.TargetControl}' not found.");
                if (!string.IsNullOrWhiteSpace(ctrl.Text)) return (true, string.Empty);
                return (false, $"{assertion.Description} (control text was empty)");
            }
            case AssertionKind.ControlVisible:
            {
                var ctrl = session.GetControl<Control>(assertion.TargetControl);
                if (ctrl is null) return (false, $"Control '{assertion.TargetControl}' not found.");
                var expected = string.Equals(assertion.ExpectedValue, "true", StringComparison.OrdinalIgnoreCase);
                if (ctrl.Visible == expected) return (true, string.Empty);
                return (false, $"{assertion.Description} (Visible was {ctrl.Visible})");
            }
            case AssertionKind.ListBoxCountEquals:
            {
                var list = session.GetControl<ListBox>(assertion.TargetControl);
                if (list is null) return (false, $"ListBox '{assertion.TargetControl}' not found.");
                if (int.TryParse(assertion.ExpectedValue, out var expectedCount) && list.Items.Count == expectedCount)
                    return (true, string.Empty);
                return (false, $"{assertion.Description} (expected {assertion.ExpectedValue} item(s), got {list.Items.Count})");
            }
            case AssertionKind.ListBoxItemContains:
            {
                var list = session.GetControl<ListBox>(assertion.TargetControl);
                if (list is null) return (false, $"ListBox '{assertion.TargetControl}' not found.");

                if (assertion.ItemIndex is int idx)
                {
                    if (idx < 0 || idx >= list.Items.Count)
                        return (false, $"{assertion.Description} (ListBox has {list.Items.Count} item(s), missing index {idx})");
                    var text = list.Items[idx]?.ToString() ?? string.Empty;
                    if (text.Contains(assertion.ExpectedValue, StringComparison.OrdinalIgnoreCase)) return (true, string.Empty);
                    return (false, $"{assertion.Description} (item {idx} was \"{text}\")");
                }

                foreach (var item in list.Items)
                {
                    if ((item?.ToString() ?? string.Empty).Contains(assertion.ExpectedValue, StringComparison.OrdinalIgnoreCase))
                        return (true, string.Empty);
                }
                return (false, $"{assertion.Description} (no matching item in ListBox)");
            }
            case AssertionKind.MessageBoxShown:
            {
                var msgs = session.Context.CapturedMessages;
                if (msgs.Count == 0) return (false, $"{assertion.Description} (no MessageBox was shown)");
                if (string.IsNullOrEmpty(assertion.ExpectedValue)) return (true, string.Empty);
                if (msgs.Any(m => m.Text.Contains(assertion.ExpectedValue, StringComparison.OrdinalIgnoreCase)))
                    return (true, string.Empty);
                return (false, $"{assertion.Description} (MessageBox text was \"{msgs[0].Text}\")");
            }
            case AssertionKind.NoMessageBoxShown:
            {
                var msgs = session.Context.CapturedMessages;
                if (msgs.Count == 0) return (true, string.Empty);
                return (false, $"{assertion.Description} (unexpected MessageBox: \"{msgs[0].Text}\")");
            }
            default:
                return (false, $"Unsupported assertion: {assertion.Kind}");
        }
    }

    private static GradeCheckResult EvaluateStructureRule(
        StructureRule rule,
        SyntaxTree? userTree,
        SemanticModel? semanticModel,
        VisualBasicCompilation compilation)
    {
        if (userTree is null || semanticModel is null)
        {
            return new GradeCheckResult("OOP Structure", "Structure", false, "Missing Form1.vb syntax tree.");
        }

        var root = userTree.GetRoot();
        var customClasses = root.DescendantNodes()
            .OfType<ClassBlockSyntax>()
            .Where(c => !string.Equals(c.ClassStatement.Identifier.ValueText, "Form1", StringComparison.OrdinalIgnoreCase))
            .ToList();

        switch (rule.Kind)
        {
            case StructureRuleKind.DefinesCustomClassAndInstantiates:
            {
                var instantiatesCustom = root.DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Any(obj =>
                    {
                        var type = semanticModel.GetTypeInfo(obj).Type;
                        return type is not null
                               && SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly)
                               && !string.Equals(type.Name, "Form1", StringComparison.OrdinalIgnoreCase);
                    });

                var ok = customClasses.Count > 0 && instantiatesCustom;
                return new GradeCheckResult("OOP Structure", "Structure", ok,
                    ok ? rule.Description : $"Missing requirement: {rule.Description}");
            }

            case StructureRuleKind.DefinesEncapsulatedClass:
            {
                var ok = customClasses.Any(cls =>
                {
                    var hasPrivateField = cls.Members
                        .OfType<FieldDeclarationSyntax>()
                        .Any(f => f.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)));

                    var hasPublicAccessor = cls.Members.Any(member =>
                    {
                        ISymbol? sym = member switch
                        {
                            MethodBlockSyntax mb => semanticModel.GetDeclaredSymbol(mb.SubOrFunctionStatement),
                            PropertyBlockSyntax pb => semanticModel.GetDeclaredSymbol(pb.PropertyStatement),
                            _ => null
                        };
                        return sym is not null && sym.DeclaredAccessibility == Accessibility.Public;
                    });

                    return hasPrivateField && hasPublicAccessor;
                });

                return new GradeCheckResult("OOP Structure", "Structure", ok,
                    ok ? rule.Description : $"Missing requirement: {rule.Description}");
            }

            case StructureRuleKind.DefinesInheritance:
            {
                var ok = customClasses.Any(cls =>
                    cls.Inherits.Any(inh => inh.Types.Any(t =>
                    {
                        var baseType = semanticModel.GetTypeInfo(t).Type;
                        return baseType is not null
                               && SymbolEqualityComparer.Default.Equals(baseType.ContainingAssembly, compilation.Assembly)
                               && !string.Equals(baseType.Name, "Form1", StringComparison.OrdinalIgnoreCase);
                    })));

                return new GradeCheckResult("OOP Structure", "Structure", ok,
                    ok ? rule.Description : $"Missing requirement: {rule.Description}");
            }

            case StructureRuleKind.DefinesPolymorphismOverride:
            {
                var baseClassesWithOverridable = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
                foreach (var cls in customClasses)
                {
                    var hasOverridable = cls.Members.Any(m => m switch
                    {
                        MethodBlockSyntax mb => mb.SubOrFunctionStatement.Modifiers.Any(mod =>
                            mod.IsKind(SyntaxKind.OverridableKeyword) || mod.IsKind(SyntaxKind.MustOverrideKeyword)),
                        PropertyBlockSyntax pb => pb.PropertyStatement.Modifiers.Any(mod =>
                            mod.IsKind(SyntaxKind.OverridableKeyword) || mod.IsKind(SyntaxKind.MustOverrideKeyword)),
                        MethodStatementSyntax ms => ms.Modifiers.Any(mod =>
                            mod.IsKind(SyntaxKind.MustOverrideKeyword)),
                        _ => false
                    });

                    if (hasOverridable && semanticModel.GetDeclaredSymbol(cls.ClassStatement) is INamedTypeSymbol clsSym)
                    {
                        baseClassesWithOverridable.Add(clsSym);
                    }
                }

                var hasOverridesInDerived = customClasses.Any(cls =>
                    cls.Inherits.Count > 0 && cls.Members.Any(m => m switch
                    {
                        MethodBlockSyntax mb => mb.SubOrFunctionStatement.Modifiers.Any(mod => mod.IsKind(SyntaxKind.OverridesKeyword)),
                        PropertyBlockSyntax pb => pb.PropertyStatement.Modifiers.Any(mod => mod.IsKind(SyntaxKind.OverridesKeyword)),
                        _ => false
                    }));

                var usesBaseTypedReference = root.DescendantNodes()
                    .Select(node => node switch
                    {
                        ModifiedIdentifierSyntax mid => GetSymbolType(semanticModel.GetDeclaredSymbol(mid)),
                        ParameterSyntax param => GetSymbolType(semanticModel.GetDeclaredSymbol(param)),
                        _ => null
                    })
                    .Any(type => type is not null && ReferencesAnyBaseType(type, baseClassesWithOverridable));

                var ok = baseClassesWithOverridable.Count > 0 && hasOverridesInDerived && usesBaseTypedReference;
                return new GradeCheckResult("OOP Structure", "Structure", ok,
                    ok ? rule.Description : $"Missing requirement: {rule.Description}");
            }

            case StructureRuleKind.DefinesInterfaceAndImplements:
            {
                var hasInterface = root.DescendantNodes().OfType<InterfaceBlockSyntax>().Any();
                var hasImplementingClass = customClasses.Any(cls =>
                    cls.Implements.Any(imp => imp.Types.Any(t =>
                        semanticModel.GetTypeInfo(t).Type?.TypeKind == TypeKind.Interface)));

                var ok = hasInterface && hasImplementingClass;
                return new GradeCheckResult("OOP Structure", "Structure", ok,
                    ok ? rule.Description : $"Missing requirement: {rule.Description}");
            }

            default:
                return new GradeCheckResult("OOP Structure", "Structure", false, $"Unknown structure rule: {rule.Kind}");
        }
    }

    private static ITypeSymbol? GetSymbolType(ISymbol? symbol) => symbol switch
    {
        ILocalSymbol local => local.Type,
        IFieldSymbol field => field.Type,
        IParameterSymbol param => param.Type,
        _ => null
    };

    private static bool ReferencesAnyBaseType(ITypeSymbol type, HashSet<ITypeSymbol> baseTypes)
    {
        if (baseTypes.Contains(type)) return true;
        if (type is IArrayTypeSymbol arr && baseTypes.Contains(arr.ElementType)) return true;
        if (type is INamedTypeSymbol named && named.TypeArguments.Any(baseTypes.Contains)) return true;
        return false;
    }
}
