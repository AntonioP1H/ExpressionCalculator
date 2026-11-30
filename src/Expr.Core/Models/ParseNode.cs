namespace Expr.Core.Models;

public sealed class ParseNode
{
    public string Symbol { get; set; }
    public string? TokenText { get; set; }
    public int Position { get; set; }
    public string? Rule { get; set; }
    public List<ParseNode> Children { get; set; }
    public decimal? Value { get; set; }

    public ParseNode(string symbol, IEnumerable<ParseNode>? children = null, string? tokenText = null, int position = 0, string? rule = null)
    {
        Symbol = symbol; Children = children?.ToList() ?? []; TokenText = tokenText; Position = position; Rule = rule;
    }

    public bool IsLeaf => Children.Count == 0;
    public ParseNode DeepClone() => new(Symbol, Children.Select(x => x.DeepClone()), TokenText, Position, Rule) { Value = Value };
}

public sealed record DerivationStep(int Number, string Form, string Rule, string ExpandedSymbol);
public sealed record EvaluationTraceStep(int Number, ParseNode Node, string Expression, decimal Value);
public sealed record EvaluationResult(decimal Value, ParseNode AstRoot);
