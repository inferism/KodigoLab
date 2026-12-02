using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.VisualBasic;
using Microsoft.CodeAnalysis.VisualBasic.Syntax;

namespace KodigoLab.VbEngine;

/// <summary>
/// Injects ExecutionGuard.Tick() at the top of VB.NET loops so accidental infinite loops
/// terminate cleanly instead of freezing the browser's single WASM thread.
/// </summary>
internal sealed class LoopGuardRewriter : VisualBasicSyntaxRewriter
{
    private static readonly StatementSyntax TickStatement =
        SyntaxFactory.ParseExecutableStatement("Global.KodigoLab.VbEngine.ExecutionGuard.Tick()\n");

    public override SyntaxNode? VisitWhileBlock(WhileBlockSyntax node)
    {
        var visited = (WhileBlockSyntax)base.VisitWhileBlock(node)!;
        return visited.WithStatements(visited.Statements.Insert(0, TickStatement));
    }

    public override SyntaxNode? VisitDoLoopBlock(DoLoopBlockSyntax node)
    {
        var visited = (DoLoopBlockSyntax)base.VisitDoLoopBlock(node)!;
        return visited.WithStatements(visited.Statements.Insert(0, TickStatement));
    }

    public override SyntaxNode? VisitForBlock(ForBlockSyntax node)
    {
        var visited = (ForBlockSyntax)base.VisitForBlock(node)!;
        return visited.WithStatements(visited.Statements.Insert(0, TickStatement));
    }

    public override SyntaxNode? VisitForEachBlock(ForEachBlockSyntax node)
    {
        var visited = (ForEachBlockSyntax)base.VisitForEachBlock(node)!;
        return visited.WithStatements(visited.Statements.Insert(0, TickStatement));
    }
}
