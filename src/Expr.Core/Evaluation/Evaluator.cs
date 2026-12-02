using System.Globalization;
using Expr.Core.Models;

namespace Expr.Core.Evaluation;

public sealed class Evaluator
{
    public EvaluationResult Evaluate(ParseNode parseTree)
    {
        decimal value;
        try { value = EvaluateParseTree(parseTree); }
        catch (OverflowException ex) { throw new InvalidOperationException("Rezultatul depășește domeniul numeric decimal.", ex); }
        var ast = ToAst(parseTree);
        EvaluateAst(ast);
        return new(value, ast);
    }

    public decimal EvaluateParseTree(ParseNode node)
    {
        decimal result;
        if (node.Symbol == "NUM")
        {
            if (!decimal.TryParse(node.TokenText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out result))
                throw new InvalidOperationException($"Numărul «{node.TokenText}» nu poate fi reprezentat ca decimal.");
        }
        else if (node.Symbol is "E" or "T")
        {
            result = node.Children.Count switch
            {
                1 => EvaluateParseTree(node.Children[0]),
                3 => ApplyBinary(node.Children[1].TokenText ?? node.Children[1].Symbol,
                    EvaluateParseTree(node.Children[0]), EvaluateParseTree(node.Children[2])),
                _ => throw new InvalidOperationException($"Arbore invalid pentru neterminalul {node.Symbol}.")
            };
        }
        else if (node.Symbol == "F")
        {
            result = node.Children.Count switch
            {
                1 => EvaluateParseTree(node.Children[0]),
                2 => ApplyUnary(node.Children[0].TokenText ?? node.Children[0].Symbol, EvaluateParseTree(node.Children[1])),
                3 => EvaluateParseTree(node.Children[1]),
                _ => throw new InvalidOperationException("Arbore invalid pentru factor.")
            };
        }
        else if (node.TokenText is not null && decimal.TryParse(node.TokenText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
            result = number;
        else throw new InvalidOperationException($"Nod neașteptat în arbore: {node.Symbol}.");
        node.Value = result;
        return result;
    }

    private static decimal ApplyBinary(string op, decimal left, decimal right) => op switch
    {
        "+" => checked(left + right), "-" => checked(left - right), "*" => checked(left * right),
        "/" when right != 0 => left / right, "/" => throw new DivideByZeroException("Împărțire la zero."),
        _ => throw new InvalidOperationException($"Operator necunoscut: {op}.")
    };

    private static decimal ApplyUnary(string op, decimal value) => op switch
    {
        "+" => value, "-" => checked(-value), _ => throw new InvalidOperationException($"Operator unar necunoscut: {op}.")
    };

    public ParseNode ToAst(ParseNode node)
    {
        if (node.Symbol == "NUM" || (node.IsLeaf && decimal.TryParse(node.TokenText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _)))
            return new ParseNode("NUM", tokenText: node.TokenText, position: node.Position);
        if (node.Symbol is "E" or "T")
        {
            if (node.Children.Count == 1) return ToAst(node.Children[0]);
            if (node.Children.Count == 3)
            {
                var op = node.Children[1].TokenText ?? node.Children[1].Symbol;
                return new ParseNode(op, [ToAst(node.Children[0]), ToAst(node.Children[2])], rule: $"{op}");
            }
        }
        if (node.Symbol == "F")
        {
            if (node.Children.Count == 1) return ToAst(node.Children[0]);
            if (node.Children.Count == 2)
            {
                var op = node.Children[0].TokenText ?? node.Children[0].Symbol;
                return new ParseNode(op, [ToAst(node.Children[1])], rule: $"unary {op}");
            }
            if (node.Children.Count == 3) return ToAst(node.Children[1]);
        }
        if (node.Symbol is "+" or "-") return new ParseNode(node.Symbol, node.Children.Select(ToAst));
        if (node.Children.Count == 1) return ToAst(node.Children[0]);
        throw new InvalidOperationException($"Nu pot transforma nodul {node.Symbol} în AST.");
    }

    public decimal EvaluateAst(ParseNode node)
    {
        if (node.Symbol == "NUM")
        {
            if (!decimal.TryParse(node.TokenText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
                throw new InvalidOperationException($"Numărul «{node.TokenText}» nu poate fi reprezentat ca decimal.");
            node.Value = number; return number;
        }
        var values = node.Children.Select(EvaluateAst).ToArray();
        decimal result;
        try
        {
            result = node.Symbol switch
            {
                "+" when values.Length == 1 => values[0],
                "-" when values.Length == 1 => checked(-values[0]),
                "+" when values.Length == 2 => checked(values[0] + values[1]),
                "-" when values.Length == 2 => checked(values[0] - values[1]),
                "*" when values.Length == 2 => checked(values[0] * values[1]),
                "/" when values.Length == 2 && values[1] != 0 => values[0] / values[1],
                "/" when values.Length == 2 => throw new DivideByZeroException("Împărțire la zero."),
                _ => throw new InvalidOperationException($"Operator sau structură invalidă: {node.Symbol}.")
            };
        }
        catch (OverflowException) { throw new InvalidOperationException("Rezultatul depășește domeniul numeric decimal."); }
        node.Value = result; return result;
    }
}
