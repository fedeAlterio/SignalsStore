using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SignalStore.Engine.Scripting.VariableNames.Helpers;

public static class NamesInScriptHelpers
{
    public const string RootOfEveryVariable = "Variables";

    static readonly CSharpParseOptions LanguageOfTheScripts = new(LanguageVersion.CSharp12);

    public static NamesOfAScript NamesTheScriptDoesNotDeclare(this string source)
    {
        var tree = source.ToTheBodyOfAMethod();
        var declarations = CSharpCompilation.Create("names", [tree]).GetSemanticModel(tree);
        var names = tree.GetRoot().DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Where(IsTheStartOfAValue)
            .Where(name => !declarations.IsDeclaredByTheScript(name))
            .Select(ToTheWholeName)
            .Where(static name => name.Segments.Count > 0)
            .ToList();
        return new NamesOfAScript(names, tree.SyntaxProblems());
    }

    static IReadOnlyList<ProblemInAScript> SyntaxProblems(this SyntaxTree tree) =>
    [
        .. tree.GetDiagnostics()
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(static diagnostic =>
            {
                var (line, column) = diagnostic.Location.PositionInTheScript();
                return new ProblemInAScript(line, column, diagnostic.GetMessage(CultureInfo.InvariantCulture));
            })
    ];

    static (int Line, int Column) PositionInTheScript(this Location location)
    {
        var position = location.GetLineSpan().StartLinePosition;
        return (position.Line, position.Character + 1);
    }

    static SyntaxTree ToTheBodyOfAMethod(this string source)
    {
        var expression = SyntaxFactory.ParseExpression(source, options: LanguageOfTheScripts);
        var isAnExpression = !expression.ContainsDiagnostics && expression.ToFullString().Trim() == source.Trim();
        return CSharpSyntaxTree.ParseText(isAnExpression ? $"class Script {{ async object Run() {{ return\n{source}\n; }} }}" : $"class Script {{ async object Run() {{\n{source}\n }} }}", LanguageOfTheScripts);
    }

    static bool IsTheStartOfAValue(IdentifierNameSyntax name) =>
        !SyntaxFacts.IsInTypeOnlyContext(name)
        && name.Parent switch
        {
            MemberAccessExpressionSyntax access => access.Expression == name,
            InvocationExpressionSyntax call => call.Expression != name,
            MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax => false,
            AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment => assignment.Right == name,
            _ => true
        };

    static bool IsDeclaredByTheScript(this SemanticModel declarations, IdentifierNameSyntax name)
    {
        var symbol = declarations.GetSymbolInfo(name);
        return symbol.Symbol is not null || symbol.CandidateSymbols.Length > 0;
    }

    static NameInAScript ToTheWholeName(IdentifierNameSyntax start)
    {
        var segments = new List<string> { start.Identifier.ValueText };
        ExpressionSyntax wholeName = start;
        while (wholeName.Parent is MemberAccessExpressionSyntax access && access.Expression == wholeName)
        {
            segments.Add(access.Name.Identifier.ValueText);
            wholeName = access;
        }

        var isBelowTheRoot = segments[0] == RootOfEveryVariable;
        var (line, column) = start.GetLocation().PositionInTheScript();
        var rootAsWritten = isBelowTheRoot && segments.Count > 1 ? $"{RootOfEveryVariable}.{segments[1]}" : segments[0];
        return new NameInAScript(isBelowTheRoot ? segments[1..] : segments, rootAsWritten, wholeName.IsAssigned(), line, column);
    }

    static bool IsAssigned(this ExpressionSyntax expression) => expression.Parent switch
    {
        AssignmentExpressionSyntax assignment => assignment.Left == expression,
        ArgumentSyntax { Parent: TupleExpressionSyntax tuple } => tuple.IsAssigned(),
        ParenthesizedExpressionSyntax parenthesized => parenthesized.IsAssigned(),
        PrefixUnaryExpressionSyntax prefix => prefix.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression,
        PostfixUnaryExpressionSyntax postfix => postfix.Kind() is SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression,
        _ => false
    };
}
