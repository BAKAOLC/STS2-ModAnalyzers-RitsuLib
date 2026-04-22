using STS2RitsuLib.Scaffolding.Content;

namespace ModAnalyzers.Sample.Cards;

/// <summary>
///     No <c>[Register*]</c> attribute is present, so RLA004 should fire (in addition to the
///     RLA001 localization errors).
/// </summary>
public class UnregisteredCard : ModCardTemplate;