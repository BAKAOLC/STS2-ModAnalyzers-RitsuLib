using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace STS2RitsuLib.ModAnalyzers
{
    /// <summary>
    ///     Verifies that each RitsuLib content model has localization entries for its fixed public
    ///     entry id (mirrors <c>ModContentRegistry.GetFixedPublicEntry</c>:
    ///     <c>{MOD}_{CATEGORY}_{TYPENAME}</c>). Also flags direct extensions of the vanilla Core
    ///     model types that bypass the <c>Mod*Template</c> scaffolding.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class LocalizationAnalyzer : DiagnosticAnalyzer
    {
        public const string DiagnosticId = "RLA001";
        public const string NoLocId = "RLA002";
        public const string ModTemplateRuleId = "RLA003";

        private const string AbstractModelFullName = "MegaCrit.Sts2.Core.Models.AbstractModel";

        private const string Category = "Localization";

        /// <summary>
        ///     Per-category localization requirements keyed by the vanilla category-type full name.
        ///     The <c>LocFile</c> is the JSON file stem, and each <c>Key</c> is the suffix appended to
        ///     the computed <c>{MOD}_{CATEGORY}_{TYPENAME}</c> stem.
        /// </summary>
        private static readonly Dictionary<string, CategorySpec> CategorySpecs = new(StringComparer.Ordinal)
        {
            ["MegaCrit.Sts2.Core.Models.CardModel"] =
                new("cards", "STS2RitsuLib.Scaffolding.Content.ModCardTemplate",
                    new RequiredEntry("title", "SYMBOLNAME"),
                    new RequiredEntry("description", "")),
            ["MegaCrit.Sts2.Core.Models.PotionModel"] =
                new("potions", "STS2RitsuLib.Scaffolding.Content.ModPotionTemplate",
                    new RequiredEntry("title", "SYMBOLNAME"),
                    new RequiredEntry("description", "")),
            ["MegaCrit.Sts2.Core.Models.RelicModel"] =
                new("relics", "STS2RitsuLib.Scaffolding.Content.ModRelicTemplate",
                    new RequiredEntry("title", "SYMBOLNAME"),
                    new RequiredEntry("description", ""),
                    new RequiredEntry("flavor", "")),
            ["MegaCrit.Sts2.Core.Models.PowerModel"] =
                new("powers", "STS2RitsuLib.Scaffolding.Content.ModPowerTemplate",
                    new RequiredEntry("title", "SYMBOLNAME"),
                    new RequiredEntry("description", ""),
                    new RequiredEntry("smartDescription", "")),
            ["MegaCrit.Sts2.Core.Models.OrbModel"] =
                new("orbs", "STS2RitsuLib.Scaffolding.Content.ModOrbTemplate",
                    new RequiredEntry("title", "SYMBOLNAME"),
                    new RequiredEntry("description", ""),
                    new RequiredEntry("smartDescription", "")),
            ["MegaCrit.Sts2.Core.Models.CharacterModel"] =
                new("characters", "STS2RitsuLib.Scaffolding.Characters.ModCharacterTemplate",
                    new RequiredEntry("title", "SYMBOLNAME"),
                    new RequiredEntry("description", "Character selection description.")),
            ["MegaCrit.Sts2.Core.Models.ActModel"] =
                new("acts", "STS2RitsuLib.Scaffolding.Content.ModActTemplate",
                    new RequiredEntry("title", "SYMBOLNAME")),
            ["MegaCrit.Sts2.Core.Models.MonsterModel"] =
                new("monsters", "STS2RitsuLib.Scaffolding.Content.ModMonsterTemplate",
                    new RequiredEntry("name", "SYMBOLNAME")),
            ["MegaCrit.Sts2.Core.Models.EnchantmentModel"] =
                new("enchantments", "STS2RitsuLib.Scaffolding.Content.ModEnchantmentTemplate",
                    new RequiredEntry("title", "SYMBOLNAME"),
                    new RequiredEntry("description", "")),
            ["MegaCrit.Sts2.Core.Models.AfflictionModel"] =
                new("afflictions", "STS2RitsuLib.Scaffolding.Content.ModAfflictionTemplate",
                    new RequiredEntry("title", "SYMBOLNAME"),
                    new RequiredEntry("description", "")),
            ["MegaCrit.Sts2.Core.Models.AncientEventModel"] =
                new("ancients", "STS2RitsuLib.Scaffolding.Content.ModAncientEventTemplate",
                    new RequiredEntry("title", "SYMBOLNAME"),
                    new RequiredEntry("epithet", "")),
            ["MegaCrit.Sts2.Core.Models.EventModel"] =
                new("events", "STS2RitsuLib.Scaffolding.Content.ModEventTemplate",
                    new RequiredEntry("title", "SYMBOLNAME")),
            ["MegaCrit.Sts2.Core.Models.EncounterModel"] =
                new("encounters", "STS2RitsuLib.Scaffolding.Content.ModEncounterTemplate",
                    new RequiredEntry("title", "SYMBOLNAME")),
        };

        private static readonly LocalizableString Title = new LocalizableResourceString(nameof(Resources.RLA001Title),
            Resources.ResourceManager, typeof(Resources));

        private static readonly LocalizableString MessageFormat = new LocalizableResourceString(
            nameof(Resources.RLA001MessageFormat), Resources.ResourceManager, typeof(Resources));

        private static readonly LocalizableString Description = new LocalizableResourceString(
            nameof(Resources.RLA001Description), Resources.ResourceManager, typeof(Resources));

        private static readonly LocalizableString NoLocTitle = new LocalizableResourceString(
            nameof(Resources.RLA002Title),
            Resources.ResourceManager, typeof(Resources));

        private static readonly LocalizableString NoLocDescription = new LocalizableResourceString(
            nameof(Resources.RLA002Description), Resources.ResourceManager, typeof(Resources));

        private static readonly LocalizableString ModTemplateTitle = new LocalizableResourceString(
            nameof(Resources.RLA003Title), Resources.ResourceManager, typeof(Resources));

        private static readonly LocalizableString ModTemplateFormat = new LocalizableResourceString(
            nameof(Resources.RLA003MessageFormat), Resources.ResourceManager, typeof(Resources));

        private static readonly LocalizableString ModTemplateDescription = new LocalizableResourceString(
            nameof(Resources.RLA003Description), Resources.ResourceManager, typeof(Resources));

        private static readonly DiagnosticDescriptor Rule = new(DiagnosticId, Title, MessageFormat, Category,
            DiagnosticSeverity.Error, true, Description);

        private static readonly DiagnosticDescriptor NoLoc = new(NoLocId, NoLocTitle, NoLocDescription, Category,
            DiagnosticSeverity.Warning, true, customTags: "CompilationEnd");

        private static readonly DiagnosticDescriptor ModTemplateRule = new(ModTemplateRuleId, ModTemplateTitle,
            ModTemplateFormat, Category, DiagnosticSeverity.Warning, true,
            ModTemplateDescription);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
            [Rule, NoLoc, ModTemplateRule, LoggingDiagnostic.Fake];

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterCompilationStartAction(OnCompilationStart);
        }

        private static void OnCompilationStart(CompilationStartAnalysisContext context)
        {
            var localizationByFile =
                ModIdResolver.LoadLocalizationKeys(context.Options, out var anyLocalizationSeen);
            var modId = ModIdResolver.TryResolveModId(context.Options, out var manifestSeen);

            var modStem = string.IsNullOrWhiteSpace(modId) ? null : Extensions.NormalizePublicStem(modId!);

            context.RegisterSymbolAction(
                symbolContext => CheckSymbol(symbolContext, modStem, localizationByFile),
                SymbolKind.NamedType);

            context.RegisterCompilationEndAction(endContext =>
            {
                if (manifestSeen && anyLocalizationSeen) return;
                endContext.ReportDiagnostic(Diagnostic.Create(NoLoc, null));
            });
        }

        private static void CheckSymbol(SymbolAnalysisContext context, string? modStem,
            Dictionary<string, HashSet<string>> localizationByFile)
        {
            if (context.Symbol is not INamedTypeSymbol namedTypeSymbol) return;
            if (namedTypeSymbol.IsAbstract || namedTypeSymbol.IsStatic) return;

            var categorySpec =
                ResolveCategorySpec(namedTypeSymbol, out var categoryFullName, out var categoryShortName);
            if (categorySpec == null) return;

            if (!InheritsFrom(namedTypeSymbol, categorySpec.TemplateFullName))
            {
                var diagnostic = Diagnostic.Create(ModTemplateRule, namedTypeSymbol.Locations[0],
                    categorySpec.TemplateFullName, categoryFullName!);
                context.ReportDiagnostic(diagnostic);
            }

            if (string.IsNullOrEmpty(modStem)) return;

            var categoryStem = Extensions.SlugifyCategory(categoryShortName!);
            var typeStem = Extensions.NormalizePublicStem(namedTypeSymbol.Name);
            var fullEntry = $"{modStem}_{categoryStem}_{typeStem}";

            if (!localizationByFile.TryGetValue(categorySpec.LocFile, out var bucket))
                bucket = new(StringComparer.OrdinalIgnoreCase);

            Dictionary<string, string>? missingKeys = null;
            foreach (var entry in categorySpec.RequiredEntries)
            {
                var fullKey = $"{fullEntry}.{entry.Key}";
                if (bucket.Contains(fullKey)) continue;

                missingKeys ??= new(StringComparer.Ordinal);
                var defaultValue = entry.DefaultValue.Replace("SYMBOLNAME", namedTypeSymbol.Name);
                missingKeys[fullKey] = defaultValue;
            }

            if (missingKeys == null) return;

            var builder = ImmutableDictionary.CreateBuilder<string, string?>();
            builder.Add("LOCFILES", categorySpec.LocFile + ".json");
            foreach (var kv in missingKeys) builder.Add(kv.Key, kv.Value);

            var report = Diagnostic.Create(Rule, namedTypeSymbol.Locations[0], builder.ToImmutable(),
                JoinKeys(missingKeys), namedTypeSymbol.FullName());
            context.ReportDiagnostic(report);
        }

        private static CategorySpec? ResolveCategorySpec(INamedTypeSymbol namedType,
            out string? categoryFullName, out string? categoryShortName)
        {
            var categoryType = namedType.GetCategoryType(AbstractModelFullName);
            if (categoryType == null)
            {
                categoryFullName = null;
                categoryShortName = null;
                return null;
            }

            categoryFullName = categoryType.FullName();
            categoryShortName = categoryType.Name;
            return CategorySpecs.TryGetValue(categoryFullName, out var spec) ? spec : null;
        }

        private static bool InheritsFrom(INamedTypeSymbol typeSymbol, string baseFullName)
        {
            var current = typeSymbol.BaseType;
            while (current != null)
            {
                var originalDefinitionName = current.OriginalDefinition.FullName();
                if (originalDefinitionName == baseFullName) return true;
                if (current.FullName() == baseFullName) return true;
                current = current.BaseType;
            }

            return false;
        }

        private static string JoinKeys<TValue>(IDictionary<string, TValue> dict)
        {
            var sb = new StringBuilder();
            var first = true;
            foreach (var entry in dict)
            {
                if (first) first = false;
                else sb.Append(", ");
                sb.Append(entry.Key);
            }

            return sb.ToString();
        }

        private sealed class CategorySpec(
            string locFile,
            string templateFullName,
            params RequiredEntry[] requiredEntries)
        {
            public string LocFile { get; } = locFile;
            public string TemplateFullName { get; } = templateFullName;
            public RequiredEntry[] RequiredEntries { get; } = requiredEntries;
        }

        private readonly struct RequiredEntry(string key, string defaultValue)
        {
            public string Key { get; } = key;
            public string DefaultValue { get; } = defaultValue;
        }
    }
}
