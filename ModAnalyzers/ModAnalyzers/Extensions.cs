using System;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace STS2RitsuLib.ModAnalyzers
{
    internal static class Extensions
    {
        private static readonly Regex NonAlphaNumericRegex = new("[^A-Za-z0-9]+", RegexOptions.Compiled);
        private static readonly Regex AcronymBoundaryRegex = new("([A-Z]+)([A-Z][a-z])", RegexOptions.Compiled);
        private static readonly Regex CamelBoundaryRegex = new("([a-z0-9])([A-Z])", RegexOptions.Compiled);
        private static readonly Regex RepeatedUnderscoreRegex = new("_+", RegexOptions.Compiled);

        public static string FullName(this INamedTypeSymbol symbol)
        {
            var format =
                SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle
                    .Omitted);
            var fullName = symbol.ContainingNamespace?.ToDisplayString(format) ?? string.Empty;
            if (fullName.Length > 0) fullName += ".";
            return fullName + symbol.Name;
        }

        public static bool ImplementsInterface(this INamedTypeSymbol typeSymbol, INamedTypeSymbol? interfaceSymbol)
        {
            return interfaceSymbol != null && typeSymbol.AllInterfaces.Contains(interfaceSymbol);
        }

        public static bool ImplementsInterfaceOrBaseClass(this INamedTypeSymbol typeSymbol, string name)
        {
            if (typeSymbol.FullName() == name) return true;

            if (Enumerable.Any(typeSymbol.AllInterfaces, @interface => @interface.FullName() == name)) return true;

            var baseType = typeSymbol.BaseType;
            while (baseType != null)
            {
                if (baseType.FullName() == name) return true;
                baseType = baseType.BaseType;
            }

            return false;
        }

        /// <summary>
        ///     Walks up the base chain from <paramref name="typeSymbol" /> until the direct base of
        ///     <c>MegaCrit.Sts2.Core.Models.AbstractModel</c> is reached — mirrors
        ///     <c>ModelDb.GetCategoryType</c> in the game.
        /// </summary>
        public static INamedTypeSymbol? GetCategoryType(this INamedTypeSymbol typeSymbol, string abstractModelFullName)
        {
            var current = typeSymbol;
            while (current?.BaseType != null)
            {
                if (current.BaseType.FullName() == abstractModelFullName) return current;
                current = current.BaseType;
            }

            return null;
        }

        /// <summary>
        ///     Mirrors <c>ModContentRegistry.NormalizePublicStem</c>: normalizes to
        ///     <c>UPPER_SNAKE_CASE</c>, splitting camel/pascal and acronym boundaries.
        /// </summary>
        public static string NormalizePublicStem(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value must not be null or whitespace.", nameof(value));

            var normalized = NonAlphaNumericRegex.Replace(value.Trim(), "_");
            normalized = AcronymBoundaryRegex.Replace(normalized, "$1_$2");
            normalized = CamelBoundaryRegex.Replace(normalized, "$1_$2");
            normalized = RepeatedUnderscoreRegex.Replace(normalized, "_");
            return normalized.Trim('_').ToUpperInvariant();
        }

        /// <summary>
        ///     Mirrors <c>ModelId.SlugifyCategory</c>: normalize the category type name then strip the
        ///     trailing <c>_MODEL</c> so e.g. <c>CardModel</c> becomes <c>CARD</c>.
        /// </summary>
        public static string SlugifyCategory(string categoryTypeName)
        {
            var normalized = NormalizePublicStem(categoryTypeName);
            const string suffix = "_MODEL";
            if (normalized.EndsWith(suffix, StringComparison.Ordinal))
                normalized = normalized.Substring(0, normalized.Length - suffix.Length);
            return normalized;
        }
    }
}
