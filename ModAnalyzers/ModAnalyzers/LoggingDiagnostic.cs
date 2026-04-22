using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace STS2RitsuLib.ModAnalyzers
{
    public static class LoggingDiagnostic
    {
        private const bool Enabled = false;

        public static readonly DiagnosticDescriptor Fake = new("RLA999", "Log", "{0}", "Logging",
            DiagnosticSeverity.Warning, true, "Logged info.");

        public static void Log(this SymbolAnalysisContext context, string msg, Location? location = null)
        {
            if (Enabled) context.ReportDiagnostic(Diagnostic.Create(Fake, location, msg));
        }
    }
}
