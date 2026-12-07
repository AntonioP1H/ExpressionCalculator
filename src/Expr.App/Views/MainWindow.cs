using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Expr.App.Controls;
using Expr.Core.Ambiguity;
using Expr.Core.Derivations;
using Expr.Core.Evaluation;
using Expr.Core.Formatting;
using Expr.Core.Lexing;
using Expr.Core.Models;
using Expr.Core.Parsing;

namespace Expr.App.Views;

public sealed class MainWindow : Window
{
    private readonly Lexer _lexer = new();
    private readonly Evaluator _evaluator = new();
    private TabControl _tabs = new();
    private TextBox _expression = new();
    private TextBlock _analysisResult = new();
    private ListBox _tokens = new();
    private ListBox _derivation = new();
    private TextBlock _derivationInfo = new();
    private TreeCanvas _tree = new();
    private CheckBox _astToggle = new();
    private ParseNode? _parseRoot;
    private ParseNode? _astRoot;
    private IReadOnlyList<DerivationStep> _steps = [];
    private int _derivationIndex;
    private IReadOnlyList<EvaluationTraceStep> _evaluationSteps = [];
    private int _evaluationIndex = -1;
    private TextBlock _evaluationInfo = new();
    private TextBox _pocketDisplay = new();
    private ListBox _history = new();
    private readonly List<string> _historyEntries = [];
    private string _lastPocketExpression = "";
    private TextBox _ambiguousInput = new();
    private ListBox _ambiguousTrees = new();
    private TreeCanvas _ambiguousCanvas = new();
    private TextBlock _ambiguousStatus = new();
    private IReadOnlyList<ParseNode> _ambiguousResults = [];

    private static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));
    private static readonly IBrush Ink = Brush("#24324A");
    private static readonly IBrush Accent = Brush("#3157C8");
    private static readonly IBrush Muted = Brush("#66758C");

    public MainWindow()
    {
        Title = "Calculator de expresii · Arbore de derivare";
        Width = 1500; Height = 950; MinWidth = 1100; MinHeight = 740; Background = Brushes.White;
        Content = BuildShell();
        AnalyzeExpression();
    }

    private Control BuildShell()
    {
        var shell = new DockPanel { Margin = new Thickness(18), LastChildFill = true };
        var header = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 0, 14) };
        header.Children.Add(new TextBlock { Text = "LIMBAJE FORMALE ȘI AUTOMATE · PROIECT", FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Accent });
        header.Children.Add(new TextBlock { Text = "Calculator de expresii cu arbore de derivare", FontSize = 27, FontWeight = FontWeight.Bold, Foreground = Ink });
        header.Children.Add(new TextBlock { Text = "Lexer → parser recursiv-descendent → arbore → evaluare. Vezi fiecare etapă, nu doar rezultatul.", FontSize = 13, Foreground = Muted });
        DockPanel.SetDock(header, Dock.Top); shell.Children.Add(header);

        _tabs = new TabControl();
        _tabs.Items.Add(new TabItem { Header = "Analizor gramatical", Content = BuildAnalysisTab() });
        _tabs.Items.Add(new TabItem { Header = "Calculator", Content = BuildPocketTab() });
        _tabs.Items.Add(new TabItem { Header = "Ambiguitate", Content = BuildAmbiguityTab() });
        _tabs.Items.Add(new TabItem { Header = "Gramatica E/T/F", Content = BuildGrammarTab() });
        shell.Children.Add(_tabs); return shell;
    }

    private Control BuildAnalysisTab()
    {
        var main = new Grid { ColumnDefinitions = new ColumnDefinitions("*, 390"), ColumnSpacing = 14 };
        var left = Card();
        left.Children.Add(Heading("1. Introdu expresia"));
        _expression = new TextBox { Text = "2 + 3 * 4", FontSize = 19, Watermark = "ex. 2 + 3 * 4", MinWidth = 420 };
        left.Children.Add(_expression);
        left.Children.Add(Row(Button("Analizează și evaluează", AnalyzeExpression), Button("Exemplu: paranteze", () => { _expression.Text = "(2 + 3) * 4"; AnalyzeExpression(); }), Button("Exemplu: asociativitate", () => { _expression.Text = "8 - 3 - 2"; AnalyzeExpression(); })));
        _analysisResult = new TextBlock { FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Accent, TextWrapping = TextWrapping.Wrap };
        left.Children.Add(_analysisResult);
        left.Children.Add(Heading("2. Arbore de derivare"));
        var treeToolbar = Row(Button("Pas anterior", () => MoveDerivation(-1)), Button("Pas următor", () => MoveDerivation(1)));
        _astToggle = new CheckBox { Content = "Afișează AST (arbore sintactic abstract)", IsChecked = false, Margin = new Thickness(8, 7) };
        _astToggle.Checked += (_, _) => RefreshTree();
        _astToggle.Unchecked += (_, _) => RefreshTree();
        treeToolbar.Children.Add(_astToggle); left.Children.Add(treeToolbar);
        _tree = new TreeCanvas();
        left.Children.Add(new ScrollViewer { Content = _tree, Height = 400, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        left.Children.Add(Heading("3. Evaluare animată · postordine (frunze → rădăcină)"));
        left.Children.Add(Row(Button("Următorul pas de evaluare", StepEvaluation), Button("Reset evaluare", ResetEvaluation)));
        _evaluationInfo = new TextBlock { FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap, Text = "Apasă «Următorul pas» pentru a calcula vizual nodurile de jos în sus." };
        left.Children.Add(_evaluationInfo);
        _derivationInfo = new TextBlock { FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap };
        left.Children.Add(_derivationInfo);

        var right = Card();
        right.Children.Add(Heading("3. Analiză lexicală · tokeni"));
        _tokens = new ListBox { Height = 150, FontFamily = new FontFamily("Consolas"), FontSize = 11 };
        right.Children.Add(_tokens);
        right.Children.Add(Heading("4. Derivarea stângă"));
        right.Children.Add(new TextBlock { Text = "Forma propozițională și regula aplicată la fiecare extindere a celui mai din stânga neterminal.", Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap });
        _derivation = new ListBox { Height = 360, FontFamily = new FontFamily("Consolas"), FontSize = 10 };
        _derivation.SelectionChanged += (_, _) =>
        {
            if (_derivation.SelectedIndex >= 0 && _derivation.SelectedIndex < _steps.Count)
            { _derivationIndex = _derivation.SelectedIndex; UpdateDerivationInfo(); }
        };
        right.Children.Add(_derivation);
        Grid.SetColumn(right, 1); main.Children.Add(left); main.Children.Add(new ScrollViewer { Content = right, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        return main;
    }

    private Control BuildPocketTab()
    {
        var panel = new StackPanel { Spacing = 12, Margin = new Thickness(14), MaxWidth = 850, HorizontalAlignment = HorizontalAlignment.Left };
        panel.Children.Add(Heading("Calculator de buzunar"));
        panel.Children.Add(new TextBlock { Text = "Tastele construiesc expresia; poți scrie și direct în afișaj. La egal, calculatorul folosește același lexer, parser și evaluator ca analizorul didactic.", Foreground = Muted, TextWrapping = TextWrapping.Wrap });
        _pocketDisplay = new TextBox { FontSize = 24, Watermark = "0", MinWidth = 480 };
        panel.Children.Add(_pocketDisplay);
        var keypad = new Grid { ColumnDefinitions = new ColumnDefinitions("*, *, *, *"), RowDefinitions = new RowDefinitions("Auto, Auto, Auto, Auto, Auto"), ColumnSpacing = 7, RowSpacing = 7, MaxWidth = 500 };
        var keys = new[] { "7", "8", "9", "/", "4", "5", "6", "*", "1", "2", "3", "-", "0", ".", "(", "+", ")", "CE", "⌫", "=" };
        for (var i = 0; i < keys.Length; i++)
        {
            var key = keys[i]; var button = Button(key, () => PressKey(key));
            Grid.SetColumn(button, i % 4); Grid.SetRow(button, i / 4); keypad.Children.Add(button);
        }
        panel.Children.Add(keypad);
        panel.Children.Add(Row(Button("Calculează", CalculatePocket), Button("Arată derivarea", ShowPocketDerivation)));
        panel.Children.Add(Heading("Istoric"));
        _history = new ListBox { Height = 180, MinWidth = 480 };
        _history.SelectionChanged += (_, _) =>
        {
            if (_history.SelectedItem is string line)
            { var separator = line.IndexOf(" = ", StringComparison.Ordinal); _pocketDisplay.Text = separator > 0 ? line[..separator] : line; }
        };
        panel.Children.Add(_history);
        return new ScrollViewer { Content = panel, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    private Control BuildAmbiguityTab()
    {
        var main = new Grid { ColumnDefinitions = new ColumnDefinitions("*, 390"), ColumnSpacing = 14 };
        var left = Card(); left.Children.Add(Heading("Modul didactic: gramatică ambiguă"));
        left.Children.Add(new TextBlock { Text = "Folosim intenționat gramatica E → E op E | n. Pentru o secvență simplă de numere și operatori, fiecare operator poate deveni rădăcina arborelui. Maximum 4 operatori pentru enumerare completă.", Foreground = Muted, TextWrapping = TextWrapping.Wrap });
        _ambiguousInput = new TextBox { Text = "2 + 3 * 4", FontSize = 18, MinWidth = 420 };
        left.Children.Add(_ambiguousInput);
        left.Children.Add(Button("Generează toți arborii", BuildAmbiguousTrees));
        _ambiguousStatus = new TextBlock { FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap, Foreground = Accent };
        left.Children.Add(_ambiguousStatus);
        _ambiguousCanvas = new TreeCanvas();
        left.Children.Add(new ScrollViewer { Content = _ambiguousCanvas, Height = 480, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        var right = Card(); right.Children.Add(Heading("Arbori posibili și rezultate"));
        _ambiguousTrees = new ListBox { Height = 610, FontSize = 11 };
        _ambiguousTrees.SelectionChanged += (_, _) => DisplaySelectedAmbiguousTree();
        right.Children.Add(_ambiguousTrees);
        Grid.SetColumn(right, 1); main.Children.Add(left); main.Children.Add(right); return main;
    }

    private Control BuildGrammarTab()
    {
        var panel = new StackPanel { Spacing = 12, Margin = new Thickness(18), MaxWidth = 1000, HorizontalAlignment = HorizontalAlignment.Left };
        panel.Children.Add(Heading("Gramatica neambiguă pentru expresii aritmetice"));
        panel.Children.Add(new TextBlock { Text = "G = (N, Σ, P, E)", FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Accent });
        panel.Children.Add(CodePanel("E → E + T | E - T | T\nT → T * F | T / F | F\nF → ( E ) | n | + F | - F"));
        panel.Children.Add(Heading("Ce exprimă fiecare neterminal?"));
        panel.Children.Add(new TextBlock { Text = "E (expresie) combină termeni prin + și -. T (termen) combină factori prin * și /. F (factor) este un număr, o expresie între paranteze sau un factor cu semn unar.", TextWrapping = TextWrapping.Wrap, Foreground = Ink });
        panel.Children.Add(Heading("De unde vin precedența și asociativitatea?"));
        panel.Children.Add(new TextBlock { Text = "Precedența: * și / apar la nivelul T, sub nivelul E, deci sunt grupate înainte de + și -. Asociativitatea la stânga: regulile E → E + T / E - T și T → T * F / T / F sunt recursive la stânga. În cod, recursivitatea la stânga este implementată cu bucle while, nu cu apeluri recursive imediate.", TextWrapping = TextWrapping.Wrap, Foreground = Ink });
        panel.Children.Add(Heading("Exemplu de derivare / evaluare"));
        panel.Children.Add(CodePanel("2 + 3 * 4\nE ⇒ E + T ⇒ T + T ⇒ F + T ⇒ 2 + T\n  ⇒ 2 + T * F ⇒ 2 + F * F ⇒ 2 + 3 * F\n  ⇒ 2 + 3 * 4\n\n3 * 4 = 12, apoi 2 + 12 = 14"));
        panel.Children.Add(Heading("Ambiguitatea gramaticii brute"));
        panel.Children.Add(CodePanel("E → E + E | E * E | n\n2 + 3 * 4\n  = 2 + (3 * 4) = 14\n  = (2 + 3) * 4 = 20\n\nDoi arbori de derivare distincți ⇒ gramatica este ambiguă."));
        panel.Children.Add(new TextBlock { Text = "Notă: laboratorul 1 explică limbajele generate, laboratorul 2 derivările și ambiguitatea, iar laboratorul 3 ordinea transformărilor și eliminarea regulilor redundante.", Foreground = Muted, TextWrapping = TextWrapping.Wrap });
        return new ScrollViewer { Content = panel, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    private void AnalyzeExpression()
    {
        _parseRoot = null; _astRoot = null; _steps = []; _evaluationSteps = [];
        _derivationIndex = 0; _evaluationIndex = -1;
        _tokens.Items.Clear(); _derivation.Items.Clear();
        _derivationInfo.Text = ""; _evaluationInfo.Text = "";
        try
        {
            var source = _expression.Text ?? "";
            if (string.IsNullOrWhiteSpace(source)) throw new ParseException("Introduceți o expresie.", 1, source);
            var tokens = _lexer.Tokenize(source);
            _parseRoot = new Parser(tokens, source).Parse();
            _tokens.Items.Clear(); foreach (var token in tokens) _tokens.Items.Add(token.ToString());
            _steps = DerivationBuilder.Build(_parseRoot);
            foreach (var step in _steps) _derivation.Items.Add($"{step.Number,2} | {step.Form,-24} | {step.Rule}");
            _derivation.SelectedIndex = 0;
            var evaluated = _evaluator.Evaluate(_parseRoot);
            _astRoot = evaluated.AstRoot;
            _evaluationSteps = EvaluationTraceBuilder.Build(_astRoot);
            _analysisResult.Text = $"Rezultat: {ExpressionFormatter.Decimal(evaluated.Value)}   ·   {tokens.Count - 1} tokeni   ·   {_steps.Count - 1} pași de derivare";
            _analysisResult.Foreground = Brush("#18834F");
            _evaluationInfo.Text = $"Animație pregătită: {_evaluationSteps.Count} operații de jos în sus.";
            RefreshTree(); UpdateDerivationInfo();
        }
        catch (ParseException ex)
        {
            _parseRoot = null; _astRoot = null; _steps = []; _evaluationSteps = [];
            _analysisResult.Text = "Eroare lexicală / sintactică:" + Environment.NewLine + ex.FormatWithCaret();
            _analysisResult.Foreground = Brush("#B42318"); _tokens.Items.Clear(); _derivation.Items.Clear(); _tree.Render(null);
            _evaluationInfo.Text = "Nu există o evaluare de animat."; _derivationInfo.Text = "";
        }
        catch (Exception ex)
        {
            _astRoot = null; _evaluationSteps = []; _evaluationIndex = -1;
            _analysisResult.Text = "Eroare la evaluare: " + ex.Message; _analysisResult.Foreground = Brush("#B42318");
            _evaluationInfo.Text = "Arborele sintactic este disponibil, dar expresia nu poate fi evaluată.";
            if (_parseRoot is not null) { _astToggle.IsChecked = false; _tree.Render(_parseRoot); UpdateDerivationInfo(); }
            else { _derivation.Items.Clear(); _tree.Render(null); }
        }
    }

    private void RefreshTree()
    {
        var showAst = _astToggle.IsChecked == true;
        var root = showAst ? _astRoot : _parseRoot;
        var highlighted = showAst && _evaluationIndex >= 0 && _evaluationIndex < _evaluationSteps.Count
            ? _evaluationSteps[_evaluationIndex].Node : null;
        ISet<ParseNode>? visibleValues = showAst
            ? _evaluationSteps.Take(_evaluationIndex + 1).Select(step => step.Node).ToHashSet()
            : null;
        _tree.Render(root, highlighted, visibleValues);
    }

    private void StepEvaluation()
    {
        if (_evaluationSteps.Count == 0) return;
        _evaluationIndex = Math.Min(_evaluationIndex + 1, _evaluationSteps.Count - 1);
        _astToggle.IsChecked = true;
        var step = _evaluationSteps[_evaluationIndex];
        _evaluationInfo.Text = $"Pas {step.Number}/{_evaluationSteps.Count}: {step.Expression} = {ExpressionFormatter.Decimal(step.Value)}. Valoarea urcă în arbore către operatorul părinte.";
        RefreshTree();
    }

    private void ResetEvaluation()
    {
        _evaluationIndex = -1;
        _evaluationInfo.Text = $"Animație resetată. {_evaluationSteps.Count} pași disponibili.";
        RefreshTree();
    }

    private void MoveDerivation(int delta)
    {
        if (_steps.Count == 0) return;
        _derivationIndex = Math.Clamp(_derivationIndex + delta, 0, _steps.Count - 1);
        _derivation.SelectedIndex = _derivationIndex; UpdateDerivationInfo();
    }

    private void UpdateDerivationInfo()
    {
        if (_steps.Count == 0 || _derivationInfo is null) return;
        var step = _steps[_derivationIndex];
        _derivationInfo.Text = $"Pas {_derivationIndex + 1}/{_steps.Count}: se extinde cel mai din stânga neterminal «{step.ExpandedSymbol}» folosind {step.Rule}.{Environment.NewLine}Formă propozițională: {step.Form}";
    }

    private void PressKey(string key)
    {
        var text = _pocketDisplay.Text ?? "";
        if (key == "CE") _pocketDisplay.Text = "";
        else if (key == "⌫") _pocketDisplay.Text = text.Length > 0 ? text[..^1] : "";
        else if (key == "=") CalculatePocket();
        else _pocketDisplay.Text = text + key;
    }

    private void CalculatePocket()
    {
        try
        {
            var expression = _pocketDisplay.Text ?? "";
            _lastPocketExpression = expression;
            var tree = new Parser(expression).Parse();
            var result = _evaluator.Evaluate(tree).Value;
            var line = $"{expression} = {ExpressionFormatter.Decimal(result)}";
            _historyEntries.Insert(0, line); if (_historyEntries.Count > 30) _historyEntries.RemoveAt(_historyEntries.Count - 1);
            _history.Items.Clear(); foreach (var entry in _historyEntries) _history.Items.Add(entry);
            _pocketDisplay.Text = ExpressionFormatter.Decimal(result);
        }
        catch (Exception ex) { _pocketDisplay.Text = "Eroare: " + ex.Message; }
    }

    private void ShowPocketDerivation()
    {
        var selected = _history.SelectedItem as string;
        var input = selected is not null && selected.Contains(" = ", StringComparison.Ordinal)
            ? selected[..selected.IndexOf(" = ", StringComparison.Ordinal)]
            : _lastPocketExpression.Length > 0 ? _lastPocketExpression : _pocketDisplay.Text ?? "";
        _expression.Text = input; _tabs.SelectedIndex = 0; AnalyzeExpression();
    }

    private void BuildAmbiguousTrees()
    {
        try
        {
            var source = _ambiguousInput.Text ?? "";
            var tokens = _lexer.Tokenize(source);
            _ambiguousResults = AmbiguousTreeBuilder.BuildAll(tokens);
            _ambiguousTrees.Items.Clear();
            for (var i = 0; i < _ambiguousResults.Count; i++)
            {
                var tree = _ambiguousResults[i];
                string value;
                try { value = ExpressionFormatter.Decimal(_evaluator.EvaluateAst(tree).Value); }
                catch (Exception ex) { value = ex.Message; }
                _ambiguousTrees.Items.Add($"Arbore {i + 1}: {ExpressionFormatter.TreeSummary(tree)} = {value}");
            }
            _ambiguousStatus.Text = $"Am găsit {_ambiguousResults.Count} arbori distincți pentru același șir. Gramatica E → E op E | n este ambiguă.";
            _ambiguousStatus.Foreground = Brush("#18834F"); _ambiguousTrees.SelectedIndex = 0;
        }
        catch (Exception ex) { _ambiguousStatus.Text = "Nu pot construi arborii: " + ex.Message; _ambiguousStatus.Foreground = Brush("#B42318"); _ambiguousTrees.Items.Clear(); _ambiguousCanvas.Render(null); }
    }

    private void DisplaySelectedAmbiguousTree()
    {
        var index = _ambiguousTrees.SelectedIndex;
        if (index < 0 || index >= _ambiguousResults.Count) return;
        var tree = _ambiguousResults[index];
        try { _evaluator.EvaluateAst(tree); } catch {  }
        _ambiguousCanvas.Render(tree);
    }

    private static StackPanel Card() => new() { Margin = new Thickness(2), Background = Brushes.White, Spacing = 9 };
    private static Control Heading(string text) => new TextBlock { Text = text, FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Ink, Margin = new Thickness(0, 3, 0, 4) };
    private static Button Button(string text, Action action)
    {
        var button = new Button { Content = text, Margin = new Thickness(0, 2, 5, 2), Padding = new Thickness(11, 7),
            Background = Brush("#EDF2FF"), Foreground = Brush("#2448A5"), CornerRadius = new CornerRadius(6) };
        button.Click += (_, _) => action(); return button;
    }
    private static StackPanel Row(params Control[] controls)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        foreach (var control in controls) row.Children.Add(control); return row;
    }
    private static Border CodePanel(string code) => new()
    {
        Background = Brush("#F2F4F8"), BorderBrush = Brush("#E0E5EF"), BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8), Padding = new Thickness(14),
        Child = new TextBlock { Text = code, FontFamily = new FontFamily("Consolas"), FontSize = 14, Foreground = Ink, TextWrapping = TextWrapping.Wrap }
    };
}
