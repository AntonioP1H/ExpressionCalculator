using Xunit;
using Expr.Core.Ambiguity;
using Expr.Core.Derivations;
using Expr.Core.Evaluation;
using Expr.Core.Lexing;
using Expr.Core.Models;
using Expr.Core.Parsing;

namespace Expr.Tests;

public sealed class ExpressionTests
{
    private static decimal Eval(string source)
    {
        var tree = new Parser(source).Parse();
        return new Evaluator().Evaluate(tree).Value;
    }

    [Theory]
    [InlineData("2 + 3 * 4", 14)]
    [InlineData("(2 + 3) * 4", 20)]
    [InlineData("8 - 3 - 2", 3)]
    [InlineData("100 / 10 / 5", 2)]
    [InlineData("2 * (3 + 4) * 5", 70)]
    [InlineData("((7))", 7)]
    [InlineData("42", 42)]
    [InlineData("-3 + +2", -1)]
    [InlineData("0.1 + 0.2", 0.3)]
    public void ParserAndEvaluator_RespectGrammar(string expression, decimal expected) => Assert.Equal(expected, Eval(expression));


    [Fact]
    public void ParseTree_UsesTheDeclaredRecursiveProductions()
    {
        var root = new Parser("2 + 3 * 4").Parse();
        Assert.Equal("E", root.Symbol);
        Assert.Equal("E", root.Children[0].Symbol);
        Assert.Equal("T", root.Children[2].Symbol);
        Assert.Equal("T", root.Children[0].Children[0].Symbol);
        Assert.Equal("T", root.Children[2].Children[0].Symbol);
        Assert.Equal("E → E + T", root.Rule);
        Assert.Equal("T → T * F", root.Children[2].Rule);
    }

    [Fact]
    public void DerivationBuilder_ProducesTerminalString()
    {
        var tree = new Parser("2 + 3 * 4").Parse();
        var steps = DerivationBuilder.Build(tree);
        Assert.Equal("E", steps[0].Form);
        Assert.Equal("2+3*4", steps[^1].Form);
        Assert.All(steps.Skip(1), x => Assert.False(string.IsNullOrWhiteSpace(x.Rule)));
    }

    [Theory]
    [InlineData("2 +", 4)]
    [InlineData("2 3", 3)]
    [InlineData("2 $ 3", 3)]
    [InlineData("(2 + 3", 1)]
    public void InvalidExpressions_ReportSourcePosition(string expression, int expectedPosition)
    {
        var error = Assert.ThrowsAny<Exception>(() => Eval(expression));
        Assert.IsType<ParseException>(error);
        Assert.Equal(expectedPosition, ((ParseException)error).Position);
    }

    [Fact]
    public void Lexer_ReportsUnknownCharacters()
    {
        var error = Assert.Throws<ParseException>(() => new Lexer().Tokenize("12 $ 3"));
        Assert.Equal(4, error.Position);
        Assert.Contains("Caracter necunoscut", error.Message);
    }

    [Fact]
    public void DivisionByZero_IsHandledAsAReadableError()
    {
        var tree = new Parser("5 / 0").Parse();
        var error = Assert.Throws<DivideByZeroException>(() => new Evaluator().Evaluate(tree));
        Assert.Contains("zero", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DecimalOverflow_IsReportedRatherThanSilentlyWrapped()
    {
        var tree = new Parser("79228162514264337593543950335 * 2").Parse();
        Assert.Throws<InvalidOperationException>(() => new Evaluator().Evaluate(tree));
    }

    [Fact]
    public void EvaluationTrace_IsGeneratedInPostOrder()
    {
        var tree = new Parser("2 + 3 * 4").Parse();
        var evaluated = new Evaluator().Evaluate(tree);
        var trace = EvaluationTraceBuilder.Build(evaluated.AstRoot);
        Assert.Equal(5, trace.Count);
        Assert.Equal(14, trace[^1].Value);
        Assert.Equal("2", trace[0].Expression);
    }

    [Fact]
    public void AmbiguousGrammar_EnumeratesBothParseTreesForMixedPrecedenceExample()
    {
        var tokens = new Lexer().Tokenize("2 + 3 * 4");
        var trees = AmbiguousTreeBuilder.BuildAll(tokens);
        Assert.Equal(2, trees.Count);
        var values = trees.Select(x => new Evaluator().EvaluateAst(x)).Order().ToArray();
        Assert.Equal(new decimal[] { 14, 20 }, values);
    }

    [Fact]
    public void AmbiguousGrammar_ProducesCatalanNumberOfTrees()
    {
        var trees = AmbiguousTreeBuilder.BuildAll(new Lexer().Tokenize("1 + 2 + 3 + 4"));
        Assert.Equal(5, trees.Count);
    }
}
