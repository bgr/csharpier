using CSharpier.Core.CSharp.SyntaxPrinter.SyntaxNodePrinters;
using CSharpier.Core.DocTypes;
using CSharpier.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpier.Core.CSharp.SyntaxPrinter;

internal static class AttributeLists
{
    public static Doc Print(
        SyntaxNode node,
        SyntaxList<AttributeListSyntax> attributeLists,
        CSharpPrintingContext context
    )
    {
        if (attributeLists.Count == 0)
        {
            return Doc.Null;
        }

        if (node is BaseFieldDeclarationSyntax)
        {
            return PrintKeepingLines(attributeLists, context);
        }

        Doc separator = node
            is TypeParameterSyntax
                or ParameterSyntax
                or ParenthesizedLambdaExpressionSyntax
                or AccessorDeclarationSyntax
            ? Doc.Line
            : Doc.HardLine;

        var printedLists = Doc.Join(separator, attributeLists, AttributeList.Print, context);

        return node is ParameterSyntax or TypeParameterSyntax
            ? printedLists
            : Doc.Concat(printedLists, separator);
    }

    // Fields keep the source's line breaks after each attribute list, so Unity style
    // `[SerializeField] int x;` stays on one line. A blank line between lists is kept.
    private static Doc PrintKeepingLines(
        SyntaxList<AttributeListSyntax> attributeLists,
        CSharpPrintingContext context
    )
    {
        using var docs = new DocListBuilder(attributeLists.Count * 3);
        for (var x = 0; x < attributeLists.Count; x++)
        {
            docs.Add(AttributeList.Print(attributeLists[x], context));

            var closeBracket = attributeLists[x].CloseBracketToken;
            var nextToken = closeBracket.GetNextToken();
            var sameLine =
                !closeBracket.TrailingTrivia.Any(o =>
                    o.RawSyntaxKind() is SyntaxKind.EndOfLineTrivia
                )
                && !Token.HasComments(closeBracket)
                && !Token.HasComments(nextToken);

            if (sameLine)
            {
                docs.Add(" ");
                continue;
            }

            docs.Add(Doc.HardLine);
            if (x < attributeLists.Count - 1)
            {
                docs.Add(ExtraNewLines.Print(nextToken.LeadingTrivia));
            }
        }

        return Doc.Concat(docs);
    }
}
