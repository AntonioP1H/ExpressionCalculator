using System.Globalization;
using Expr.Core.Models;

namespace Expr.Core.Lexing;

public sealed class Lexer
{
    public IReadOnlyList<Token> Tokenize(string input)
    {
        input ??= "";
        var tokens = new List<Token>();
        var i = 0;
        while (i < input.Length)
        {
            var ch = input[i];
            if (char.IsWhiteSpace(ch)) { i++; continue; }
            if (char.IsAsciiDigit(ch))
            {
                var start = i;
                while (i < input.Length && char.IsAsciiDigit(input[i])) i++;
                if (i < input.Length && input[i] == '.' && i + 1 < input.Length && char.IsAsciiDigit(input[i + 1]))
                {
                    i++;
                    while (i < input.Length && char.IsAsciiDigit(input[i])) i++;
                }
                var text = input[start..i];
                if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _))
                    throw new ParseException($"Numărul «{text}» depășește domeniul decimal.", start + 1, input);
                tokens.Add(new(TokenKind.Number, text, start + 1));
                continue;
            }
            var kind = ch switch
            {
                '+' => TokenKind.Plus, '-' => TokenKind.Minus, '*' => TokenKind.Multiply,
                '/' => TokenKind.Divide, '(' => TokenKind.LeftParen, ')' => TokenKind.RightParen,
                _ => (TokenKind?)null
            };
            if (kind is null) throw new ParseException($"Caracter necunoscut «{ch}» la poziția {i + 1}.", i + 1, input);
            tokens.Add(new(kind.Value, ch.ToString(), i + 1)); i++;
        }
        tokens.Add(new(TokenKind.End, "", input.Length + 1));
        return tokens;
    }
}
