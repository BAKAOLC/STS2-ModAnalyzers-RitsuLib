using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace STS2RitsuLib.ModAnalyzers
{
    /// <summary>
    ///     Warns when a concrete content model type is missing any declarative RitsuLib
    ///     <c>[Register*]</c> auto-registration attribute.
    ///     The programmatic <c>ModContentRegistry.For(modId).RegisterXxx()</c> path is not inspected
    ///     here; the assumption is that the attribute-driven surface is the preferred entry point
    ///     for most mods.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class ModelRequiresRegistration : DiagnosticAnalyzer
    {
        public const string DiagnosticId = "RLA004";

        private const string AbstractModelFullName = "MegaCrit.Sts2.Core.Models.AbstractModel";

        private const string Category = "Usage";

        /// <summary>
        ///     Vanilla model category types that require declarative registration. The value is the
        ///     (informational) full name of the matching <c>Register*Attribute</c>; multiple names
        ///     may apply for categories that split into act-scoped / shared buckets, in which case
        ///     presence of them is sufficient.
        /// </summary>
        private static readonly Dictionary<string, string[]> CategoryRegistrationAttributes =
            new(StringComparer.Ordinal)
            {
                ["MegaCrit.Sts2.Core.Models.CardModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterCardAttribute"],
                ["MegaCrit.Sts2.Core.Models.PotionModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterPotionAttribute"],
                ["MegaCrit.Sts2.Core.Models.RelicModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterRelicAttribute"],
                ["MegaCrit.Sts2.Core.Models.PowerModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterPowerAttribute"],
                ["MegaCrit.Sts2.Core.Models.CharacterModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterCharacterAttribute"],
                ["MegaCrit.Sts2.Core.Models.ActModel"] = ["STS2RitsuLib.Interop.AutoRegistration.RegisterActAttribute"],
                ["MegaCrit.Sts2.Core.Models.MonsterModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterMonsterAttribute"],
                ["MegaCrit.Sts2.Core.Models.OrbModel"] = ["STS2RitsuLib.Interop.AutoRegistration.RegisterOrbAttribute"],
                ["MegaCrit.Sts2.Core.Models.EnchantmentModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterEnchantmentAttribute"],
                ["MegaCrit.Sts2.Core.Models.AfflictionModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterAfflictionAttribute"],
                ["MegaCrit.Sts2.Core.Models.AchievementModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterAchievementAttribute"],
                ["MegaCrit.Sts2.Core.Models.SingletonModel"] =
                    ["STS2RitsuLib.Interop.AutoRegistration.RegisterSingletonAttribute"],
                ["MegaCrit.Sts2.Core.Models.AncientEventModel"] =
                [
                    "STS2RitsuLib.Interop.AutoRegistration.RegisterSharedAncientAttribute",
                    "STS2RitsuLib.Interop.AutoRegistration.RegisterActAncientAttribute",
                ],
                ["MegaCrit.Sts2.Core.Models.EventModel"] =
                [
                    "STS2RitsuLib.Interop.AutoRegistration.RegisterSharedEventAttribute",
                    "STS2RitsuLib.Interop.AutoRegistration.RegisterActEventAttribute",
                ],
                ["MegaCrit.Sts2.Core.Models.EncounterModel"] =
                [
                    "STS2RitsuLib.Interop.AutoRegistration.RegisterGlobalEncounterAttribute",
                    "STS2RitsuLib.Interop.AutoRegistration.RegisterActEncounterAttribute",
                ],
            };

        private static readonly LocalizableString Title = new LocalizableResourceString(nameof(Resources.RLA004Title),
            Resources.ResourceManager, typeof(Resources));

        private static readonly LocalizableString MessageFormat = new LocalizableResourceString(
            nameof(Resources.RLA004MessageFormat), Resources.ResourceManager, typeof(Resources));

        private static readonly LocalizableString Description = new LocalizableResourceString(
            nameof(Resources.RLA004Description), Resources.ResourceManager, typeof(Resources));

        private static readonly DiagnosticDescriptor Rule = new(DiagnosticId, Title, MessageFormat, Category,
            DiagnosticSeverity.Warning, true, Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
            [Rule];

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterSymbolAction(CheckForRegistration, SymbolKind.NamedType);
        }

        private static void CheckForRegistration(SymbolAnalysisContext context)
        {
            if (context.Symbol is not INamedTypeSymbol namedTypeSymbol) return;
            if (namedTypeSymbol.IsAbstract || namedTypeSymbol.IsStatic) return;

            var categoryType = namedTypeSymbol.GetCategoryType(AbstractModelFullName);
            if (categoryType == null) return;

            var categoryFullName = categoryType.FullName();
            if (!CategoryRegistrationAttributes.TryGetValue(categoryFullName, out var expectedAttributes)) return;

            if (HasRegistrationAttribute(namedTypeSymbol, expectedAttributes)) return;

            context.ReportDiagnostic(Diagnostic.Create(Rule, namedTypeSymbol.Locations[0], namedTypeSymbol.FullName()));
        }

        private static bool HasRegistrationAttribute(INamedTypeSymbol? typeSymbol, string[] attributeFullNames)
        {
            while (typeSymbol != null)
            {
                if ((from attrFullName in typeSymbol.GetAttributes()
                            .Select(attr => attr.AttributeClass?.OriginalDefinition.FullName()).OfType<string>()
                        from expected in attributeFullNames
                        where attrFullName == expected
                        select attrFullName).Any()) return true;

                typeSymbol = typeSymbol.BaseType;
            }

            return false;
        }
    }
}
