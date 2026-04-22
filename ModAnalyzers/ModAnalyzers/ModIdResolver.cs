using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace STS2RitsuLib.ModAnalyzers
{
    /// <summary>
    ///     Locates <c>mod_manifest.json</c> among the compilation's AdditionalFiles and extracts the
    ///     mod's <c>"id"</c> value, which is the stem used by
    ///     <c>ModContentRegistry.GetFixedPublicEntry</c>.
    /// </summary>
    internal static class ModIdResolver
    {
        /// <summary>
        ///     Returns the raw <c>"id"</c> string from <c>mod_manifest.json</c>, or <c>null</c> when
        ///     the manifest is missing / unparseable / has no id.
        /// </summary>
        public static string? TryResolveModId(AnalyzerOptions options, out bool manifestSeen)
        {
            manifestSeen = false;

            foreach (var file in from file in Enumerable.OfType<AdditionalText>(options.AdditionalFiles)
                     let name = Path.GetFileName(file.Path)
                     where string.Equals(name, "mod_manifest.json", StringComparison.OrdinalIgnoreCase)
                     select file)
            {
                manifestSeen = true;

                var text = file.GetText()?.ToString();
                if (string.IsNullOrWhiteSpace(text)) continue;

                var id = ExtractId(text!);
                if (!string.IsNullOrWhiteSpace(id)) return id;
            }

            return null;
        }

        /// <summary>
        ///     Enumerates every localization JSON known to the compilation, keyed by the file stem
        ///     (<c>cards</c>, <c>potions</c>, ...). Uses <see cref="JsonDocument" /> so the analyzer
        ///     does not hand-roll any JSON parsing.
        /// </summary>
        public static Dictionary<string, HashSet<string>> LoadLocalizationKeys(
            AnalyzerOptions options,
            out bool anyLocalizationSeen)
        {
            anyLocalizationSeen = false;
            var result = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            foreach (var file in options.AdditionalFiles)
            {
                if (file == null) continue;

                var path = file.Path;
                if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                if (path.IndexOf("localization", StringComparison.OrdinalIgnoreCase) < 0) continue;

                anyLocalizationSeen = true;

                var text = file.GetText()?.ToString();
                if (string.IsNullOrWhiteSpace(text)) continue;

                var fileKey = Path.GetFileNameWithoutExtension(path);
                if (!result.TryGetValue(fileKey, out var bucket))
                {
                    bucket = new(StringComparer.OrdinalIgnoreCase);
                    result[fileKey] = bucket;
                }

                try
                {
                    using var doc = JsonDocument.Parse(text!);
                    if (doc.RootElement.ValueKind != JsonValueKind.Object) continue;

                    foreach (var property in doc.RootElement.EnumerateObject()) bucket.Add(property.Name);
                }
                catch (JsonException)
                {
                    // Malformed JSON: silently ignored — a real parser would complain during build.
                }
            }

            return result;
        }

        private static string? ExtractId(string manifestJson)
        {
            try
            {
                using var doc = JsonDocument.Parse(manifestJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;

                if (!doc.RootElement.TryGetProperty("id", out var idElement)) return null;
                return idElement.ValueKind != JsonValueKind.String ? null : idElement.GetString();
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
