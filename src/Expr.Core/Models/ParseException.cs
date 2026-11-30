namespace Expr.Core.Models;

public sealed class ParseException : Exception
{
    public int Position { get; }
    public string SourceText { get; }
    public ParseException(string message, int position, string sourceText) : base(message)
    { Position = Math.Max(1, position); SourceText = sourceText ?? ""; }
    public string FormatWithCaret()
    {
        var index = Math.Clamp(Position - 1, 0, SourceText.Length);
        return Message + Environment.NewLine + SourceText + Environment.NewLine + new string(' ', index) + "^";
    }
}
