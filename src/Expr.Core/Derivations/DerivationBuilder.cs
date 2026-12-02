using Expr.Core.Models;

namespace Expr.Core.Derivations;

public static class DerivationBuilder
{
    public static IReadOnlyList<DerivationStep> Build(ParseNode root)
    {
        var current = new List<ParseNode> { root };
        var steps = new List<DerivationStep> { new(0, "E", "Start", "E") };
        var number = 1;
        while (true)
        {
            var index = current.FindIndex(IsNonTerminal);
            if (index < 0) break;
            var node = current[index];
            if (node.Children.Count == 0) throw new InvalidOperationException($"Neterminalul {node.Symbol} nu are copii în arbore.");
            current.RemoveAt(index); current.InsertRange(index, node.Children);
            steps.Add(new(number++, Render(current), node.Rule ?? $"{node.Symbol} → …", node.Symbol));
            if (number > 10000) throw new InvalidOperationException("Derivarea este prea lungă.");
        }
        return steps;
    }

    private static bool IsNonTerminal(ParseNode node) => node.Symbol is "E" or "T" or "F";
    private static string Render(IEnumerable<ParseNode> nodes) => string.Concat(nodes.Select(n => n.TokenText ?? n.Symbol));
}
