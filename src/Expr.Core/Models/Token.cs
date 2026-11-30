namespace Expr.Core.Models;

public enum TokenKind { Number, Plus, Minus, Multiply, Divide, LeftParen, RightParen, End }
public sealed record Token(TokenKind Kind, string Text, int Position)
{
    public override string ToString() => Kind == TokenKind.End ? "SFÂRȘIT" : $"{Kind} «{Text}» @{Position}";
}
