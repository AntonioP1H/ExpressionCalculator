using Expr.Core.Models;

namespace Expr.Core.Ambiguity;

public static class AmbiguousTreeBuilder
{
    public static IReadOnlyList<ParseNode> BuildAll(IReadOnlyList<Token> tokens, int maxOperators = 4)
    {
        var body = tokens.Where(t => t.Kind != TokenKind.End).ToList();
        if (body.Count == 0) throw new ParseException("Introduceți o expresie.", 1, "");
        if (body.Count % 2 == 0 || body.Where((_, i) => i % 2 == 0).Any(t => t.Kind != TokenKind.Number) ||
            body.Where((_, i) => i % 2 == 1).Any(t => t.Kind is not (TokenKind.Plus or TokenKind.Minus or TokenKind.Multiply or TokenKind.Divide)))
            throw new ParseException("Modul ambiguu acceptă o succesiune simplă NUMĂR operator NUMĂR; nu folosi paranteze sau operatori unari aici.", body[0].Position, string.Concat(body.Select(t => t.Text)));
        var operatorCount = (body.Count - 1) / 2;
        if (operatorCount > maxOperators)
            throw new ParseException($"Modul ambiguu este limitat la {maxOperators} operatori pentru a păstra numărul de arbori controlabil.", body[0].Position, string.Concat(body.Select(t => t.Text)));
        return BuildRange(body, 0, body.Count - 1);
    }

    private static IReadOnlyList<ParseNode> BuildRange(IReadOnlyList<Token> tokens, int start, int end)
    {
        if (start == end)
        {
            var token = tokens[start]; return [new ParseNode("NUM", tokenText: token.Text, position: token.Position)];
        }
        var results = new List<ParseNode>();
        for (var split = start + 1; split < end; split += 2)
        {
            var op = tokens[split];
            foreach (var left in BuildRange(tokens, start, split - 1))
            foreach (var right in BuildRange(tokens, split + 1, end))
                results.Add(new ParseNode(op.Text, [left.DeepClone(), right.DeepClone()], rule: $"E → E {op.Text} E"));
        }
        return results;
    }
}
