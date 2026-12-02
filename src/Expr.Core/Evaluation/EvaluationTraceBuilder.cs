using Expr.Core.Formatting;
using Expr.Core.Models;

namespace Expr.Core.Evaluation;

public static class EvaluationTraceBuilder
{
    public static IReadOnlyList<EvaluationTraceStep> Build(ParseNode astRoot)
    {
        var steps = new List<EvaluationTraceStep>();
        Visit(astRoot, steps);
        return steps;
    }

    private static void Visit(ParseNode node, List<EvaluationTraceStep> steps)
    {
        foreach (var child in node.Children) Visit(child, steps);
        if (node.Value is null) throw new InvalidOperationException("Evaluează arborele înainte de a construi animația.");
        steps.Add(new EvaluationTraceStep(steps.Count + 1, node, ExpressionFormatter.TreeSummary(node), node.Value.Value));
    }
}
