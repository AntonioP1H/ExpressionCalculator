using Expr.Core.Lexing;
using Expr.Core.Models;

namespace Expr.Core.Parsing;

public sealed class Parser
{
    private readonly IReadOnlyList<Token> _tokens;
    private readonly string _source;
    private int _index;

    public Parser(string source) : this(new Lexer().Tokenize(source), source) { }
    public Parser(IReadOnlyList<Token> tokens, string source) { _tokens = tokens; _source = source ?? ""; }

    public ParseNode Parse()
    {
        _index = 0;
        var root = ParseE();
        if (Current.Kind != TokenKind.End)
        {
            if (Current.Kind == TokenKind.Number || Current.Kind == TokenKind.LeftParen)
                throw Error($"Poziția {Current.Position}: aștept un operator, am găsit «{Current.Text}».", Current.Position);
            throw Error($"Poziția {Current.Position}: simbol neașteptat «{Current.Text}».", Current.Position);
        }
        return root;
    }

    private ParseNode ParseE()
    {
        var left = ParseT();
        while (Current.Kind is TokenKind.Plus or TokenKind.Minus)
        {
            var op = Consume(); var right = ParseT();
            var leftExpression = left.Symbol == "E" ? left : new ParseNode("E", [left], rule: "E → T");
            left = new ParseNode("E", [leftExpression, Leaf(op), right], rule: $"E → E {op.Text} T");
        }
        return left.Symbol == "E" ? left : new ParseNode("E", [left], rule: "E → T");
    }

    private ParseNode ParseT()
    {
        var left = ParseF();
        while (Current.Kind is TokenKind.Multiply or TokenKind.Divide)
        {
            var op = Consume(); var right = ParseF();
            var leftTerm = left.Symbol == "T" ? left : new ParseNode("T", [left], rule: "T → F");
            left = new ParseNode("T", [leftTerm, Leaf(op), right], rule: $"T → T {op.Text} F");
        }
        return left.Symbol == "T" ? left : new ParseNode("T", [left], rule: "T → F");
    }

    private ParseNode ParseF()
    {
        if (Current.Kind == TokenKind.Number)
        {
            var number = Consume(); return new ParseNode("F", [Leaf(number)], rule: "F → n");
        }
        if (Current.Kind == TokenKind.LeftParen)
        {
            var open = Consume(); var expression = ParseE();
            if (Current.Kind != TokenKind.RightParen)
                throw Error($"Lipsește «)» pentru paranteza deschisă la poziția {open.Position}.", open.Position);
            var close = Consume();
            return new ParseNode("F", [Leaf(open), expression, Leaf(close)], rule: "F → ( E )");
        }
        if (Current.Kind is TokenKind.Plus or TokenKind.Minus)
        {
            var op = Consume(); var factor = ParseF();
            return new ParseNode("F", [Leaf(op), factor], rule: $"F → {op.Text} F");
        }
        var token = Current;
        var expected = $"Poziția {token.Position}: aștept un număr sau «(».";
        throw Error(expected, token.Position);
    }

    private Token Current => _tokens[Math.Min(_index, _tokens.Count - 1)];
    private Token Consume() => _tokens[_index++];
    private static ParseNode Leaf(Token token) => new(token.Kind == TokenKind.Number ? "NUM" : token.Text, tokenText: token.Text, position: token.Position);
    private ParseException Error(string message, int position) => new(message, position, _source);
}
