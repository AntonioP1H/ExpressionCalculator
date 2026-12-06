using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Expr.Core.Models;

namespace Expr.App.Controls;

public sealed class TreeCanvas : Canvas
{
    private sealed record Positioned(ParseNode Node, double X, double Y);
    private static readonly IBrush Ink = Brush("#24324A");
    private static readonly IBrush NonTerminal = Brush("#E8EEFF");
    private static readonly IBrush Terminal = Brush("#E5F5EC");
    private static readonly IBrush LineBrush = Brush("#8C9BB2");

    public TreeCanvas() { Background = Brush("#FAFBFD"); }

    public void Render(ParseNode? root, ParseNode? highlightedNode = null, ISet<ParseNode>? visibleValueNodes = null)
    {
        Children.Clear();
        if (root is null) { Width = 800; Height = 120; return; }
        var positions = new Dictionary<ParseNode, (double X, double Y)>();
        var leaf = 0;
        Layout(root, 0, positions, ref leaf);
        Width = Math.Max(800, leaf * 100 + 60); Height = Math.Max(180, (MaxDepth(root) + 1) * 96 + 45);
        DrawConnections(root, positions);
        foreach (var item in Traverse(root))
        {
            var p = positions[item];
            var terminal = item.TokenText is not null || item.Symbol is "NUM" || item.Children.Count == 0;
            var label = terminal ? (item.TokenText ?? item.Symbol) : item.Symbol;
            var content = new StackPanel { Spacing = 2, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            content.Children.Add(new TextBlock { Text = label, FontSize = 13, FontWeight = FontWeight.Bold, Foreground = Ink,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center });
            if (item.Value is not null && (visibleValueNodes is null || visibleValueNodes.Contains(item)))
                content.Children.Add(new TextBlock { Text = "= " + item.Value.Value.ToString("0.############################", System.Globalization.CultureInfo.InvariantCulture),
                    FontSize = 9, Foreground = Brush("#18834F"), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center });
            var node = new Border { Width = 80, MinHeight = 42, Padding = new Thickness(5), CornerRadius = new CornerRadius(7),
                Background = terminal ? Terminal : NonTerminal,
                BorderThickness = new Thickness(ReferenceEquals(item, highlightedNode) ? 3 : 1.3),
                BorderBrush = ReferenceEquals(item, highlightedNode) ? Brush("#D97706") : (terminal ? Brush("#5A9A77") : Brush("#526EB5")),
                Child = content };
            SetLeft(node, p.X - 40); SetTop(node, p.Y - 21); Children.Add(node);
        }
    }

    private static void Layout(ParseNode node, int depth, Dictionary<ParseNode, (double X, double Y)> positions, ref int leaf)
    {
        var children = node.Children;
        double x;
        if (children.Count == 0) { x = 55 + leaf * 100; leaf++; }
        else
        {
            foreach (var child in children) Layout(child, depth + 1, positions, ref leaf);
            x = children.Average(c => positions[c].X);
        }
        positions[node] = (x, 35 + depth * 94);
    }

    private void DrawConnections(ParseNode node, Dictionary<ParseNode, (double X, double Y)> positions)
    {
        foreach (var child in node.Children)
        {
            var parent = positions[node]; var childPos = positions[child];
            Children.Add(new Line { StartPoint = new Point(parent.X, parent.Y + 22), EndPoint = new Point(childPos.X, childPos.Y - 22),
                Stroke = LineBrush, StrokeThickness = 1.5 });
            DrawConnections(child, positions);
        }
    }

    private static IEnumerable<ParseNode> Traverse(ParseNode node)
    {
        yield return node;
        foreach (var child in node.Children)
        foreach (var descendant in Traverse(child)) yield return descendant;
    }
    private static int MaxDepth(ParseNode node) => node.Children.Count == 0 ? 0 : 1 + node.Children.Max(MaxDepth);
    private static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));
}
