using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Text;

namespace STS2RitsuLib.ModAnalyzers
{
    /// <summary>
    ///     Writes missing RLA001 keys into <c>localization/eng/&lt;file&gt;.json</c> when that file
    ///     is an additional document on the project; otherwise inserts a comment snippet above the
    ///     type. English locale uses the game branch name <c>eng</c>, not ISO <c>en</c>.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(LocalizationFixProvider))]
    [Shared]
    public class LocalizationFixProvider : CodeFixProvider
    {
        public sealed override ImmutableArray<string> FixableDiagnosticIds { get; } =
            [LocalizationAnalyzer.DiagnosticId];

        public override FixAllProvider GetFixAllProvider()
        {
            return WellKnownFixAllProviders.BatchFixer;
        }

        public sealed override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var missingKeys = new Dictionary<string, string?>();
            string? locFiles = null;

            foreach (var entry in context.Diagnostics.SelectMany(diagnostic => diagnostic.Properties))
                if (entry.Key == "LOCFILES")
                    locFiles = entry.Value;
                else
                    missingKeys[entry.Key] = entry.Value;

            if (locFiles == null) return;
            if (missingKeys.Count == 0) return;

            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            if (root == null) return;

            var diagnosticSpan = context.Diagnostics.First().Location.SourceSpan;
            var declaration = root.FindToken(diagnosticSpan.Start).Parent;
            while (declaration != null && declaration.Kind() is not SyntaxKind.ClassDeclaration)
                declaration = declaration.Parent;
            if (declaration == null) return;

            var project = context.Document.Project;
            var engDoc = FindGameEnglishLocJson(project, locFiles);
            var solution = project.Solution;

            if (engDoc != null)
            {
                var existing = (await engDoc.GetTextAsync(context.CancellationToken).ConfigureAwait(false))
                    .ToString();
                if (CanMergeJsonRoot(existing))
                {
                    var docId = engDoc.Id;
                    context.RegisterCodeFix(
                        CodeAction.Create(
                            string.Format(Resources.RLA001CodeFixTitle, locFiles),
                            ct => MergeIntoEnglishLocJsonAsync(solution, docId, missingKeys, ct),
                            nameof(LocalizationFixProvider) + ":json:" + locFiles + ":" +
                            string.Join(",", missingKeys.Keys.OrderBy(k => k, StringComparer.Ordinal))
                        ),
                        context.Diagnostics
                    );
                    return;
                }
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    string.Format(Resources.RLA001CodeFixCommentTitle, locFiles),
                    c => GenerateMissingKeyComment(context.Document, declaration, missingKeys, c),
                    nameof(LocalizationFixProvider) + ":comment:" + locFiles + ":" +
                    string.Join(",", missingKeys.Keys.OrderBy(k => k, StringComparer.Ordinal))
                ),
                context.Diagnostics
            );
        }

        private static bool CanMergeJsonRoot(string existing)
        {
            try
            {
                var node = JsonNode.Parse(existing);
                return node is JsonObject;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        /// <summary>
        ///     STS2 uses <c>localization/eng/</c> for English; it is not the ISO <c>en</c> folder name.
        /// </summary>
        private static bool IsGameEnglishLocalizationPath(string path)
        {
            var n = path.Replace('\\', '/');
            return n.IndexOf("localization/eng/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static TextDocument? FindGameEnglishLocJson(Project project, string locFileName)
        {
            foreach (var doc in project.AdditionalDocuments)
            {
                var fp = doc.FilePath;
                if (fp == null) continue;
                if (!string.Equals(Path.GetFileName(fp), locFileName, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!IsGameEnglishLocalizationPath(fp)) continue;
                return doc;
            }

            return null;
        }

        private static async Task<Solution> MergeIntoEnglishLocJsonAsync(Solution solution,
            DocumentId additionalDocumentId, Dictionary<string, string?> missingKeys,
            CancellationToken cancellationToken)
        {
            var doc = solution.GetAdditionalDocument(additionalDocumentId);
            if (doc == null) return solution;

            var text = await doc.GetTextAsync(cancellationToken).ConfigureAwait(false);
            var existing = text.ToString();
            if (!TryMergeJson(existing, missingKeys, out var merged)) return solution;

            return solution.WithAdditionalDocumentText(additionalDocumentId,
                SourceText.From(merged, text.Encoding ?? Encoding.UTF8));
        }

        private static bool TryMergeJson(string existing, Dictionary<string, string?> missingKeys,
            out string merged)
        {
            merged = existing;
            try
            {
                var node = JsonNode.Parse(existing);
                if (node is not JsonObject root) return false;

                foreach (var kv in missingKeys.OrderBy(k => k.Key, StringComparer.Ordinal))
                    root[kv.Key] = JsonValue.Create(kv.Value ?? "");

                merged = root.ToJsonString(new() { WriteIndented = true });
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static async Task<Document> GenerateMissingKeyComment(Document document, SyntaxNode declaration,
            Dictionary<string, string?> missingKeys, CancellationToken cancellationToken)
        {
            var commentBuilder = new StringBuilder();

            var first = true;
            foreach (var entry in missingKeys.ToImmutableSortedDictionary())
            {
                if (first) first = false;
                else commentBuilder.AppendLine(",");
                commentBuilder.Append($"  \"{entry.Key}\": \"{entry.Value}\"");
            }

            commentBuilder.AppendLine();

            var editor = await DocumentEditor.CreateAsync(document, cancellationToken);
            var comment = SyntaxFactory.Comment(commentBuilder.ToString());

            editor.ReplaceNode(declaration, (node, _) =>
            {
                if (!node.HasLeadingTrivia) return node.WithLeadingTrivia(comment);
                var trivia = node.GetLeadingTrivia().Add(comment);
                return node.WithLeadingTrivia(trivia);
            });

            return document.WithSyntaxRoot(editor.GetChangedRoot());
        }
    }
}
