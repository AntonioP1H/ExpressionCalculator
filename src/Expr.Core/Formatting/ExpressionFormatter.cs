using System.Globalization;
using Expr.Core.Models;

namespace Expr.Core.Formatting;

public static class ExpressionFormatter
{
    public static string Decimal(decimal value) => value.ToString("0.############################", CultureInfo.InvariantCulture);
    public static string TreeSummary(ParseNode node)
    {
        if (node.Symbol == "NUM") return node.TokenText ?? "?";
        if (node.Children.Count == 1 && node.Symbol is "+" or "-") return $"{node.Symbol}{TreeSummary(node.Children[0])}";
        if (node.Children.Count == 2) return $"({TreeSummary(node.Children[0])} {node.Symbol} {TreeSummary(node.Children[1])})";
        return node.Symbol;
    }
}
