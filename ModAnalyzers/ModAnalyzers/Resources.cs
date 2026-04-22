// ReSharper disable InconsistentNaming
// Property names intentionally match embedded .resx keys (RLA###...) for nameof(...) with LocalizableResourceString.

using System.Globalization;
using System.Resources;

namespace STS2RitsuLib.ModAnalyzers
{
    /// <summary>
    ///     Hand-written accessor for <c>Resources.resx</c> so the analyzer does not depend on the
    ///     <c>ResXFileCodeGenerator</c> design-time tool (which is not reliably available when
    ///     cross-building the analyzer against a plain <c>netstandard2.0</c> SDK).
    /// </summary>
    internal static class Resources
    {
        private static ResourceManager? _resourceManager;

        /// <summary>
        ///     Lazily initialized manager over the embedded <c>Resources.resources</c> stream.
        /// </summary>
        public static ResourceManager ResourceManager =>
            _resourceManager ??= new(
                "STS2RitsuLib.ModAnalyzers.Resources", typeof(Resources).Assembly);

        public static CultureInfo? Culture { get; set; }

        public static string RLA001Title => Get(nameof(RLA001Title));
        public static string RLA001Description => Get(nameof(RLA001Description));
        public static string RLA001MessageFormat => Get(nameof(RLA001MessageFormat));
        public static string RLA001CodeFixTitle => Get(nameof(RLA001CodeFixTitle));
        public static string RLA001CodeFixCommentTitle => Get(nameof(RLA001CodeFixCommentTitle));

        public static string RLA002Title => Get(nameof(RLA002Title));
        public static string RLA002Description => Get(nameof(RLA002Description));

        public static string RLA003Title => Get(nameof(RLA003Title));
        public static string RLA003Description => Get(nameof(RLA003Description));
        public static string RLA003MessageFormat => Get(nameof(RLA003MessageFormat));

        public static string RLA004Title => Get(nameof(RLA004Title));
        public static string RLA004Description => Get(nameof(RLA004Description));
        public static string RLA004MessageFormat => Get(nameof(RLA004MessageFormat));
        public static string RLA004CodeFixTitle => Get(nameof(RLA004CodeFixTitle));

        private static string Get(string name)
        {
            return ResourceManager.GetString(name, Culture) ?? string.Empty;
        }
    }
}
