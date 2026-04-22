using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ModAnalyzers.Sample.Cards;

/// <summary>
///     Missing the <c>description</c> entry in <c>cards.json</c>, so the analyzer should emit
///     exactly one RLA001 diagnostic with a code-fix that inserts the missing JSON key.
/// </summary>
[RegisterCard(typeof(SampleCardPool))]
public class PartiallyLocalized : ModCardTemplate;