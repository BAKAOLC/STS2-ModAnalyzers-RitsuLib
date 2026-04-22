using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ModAnalyzers.Sample.Cards;

/// <summary>
///     Inherits the vanilla <see cref="CardModel" /> directly instead of going through the
///     RitsuLib <c>ModCardTemplate</c> scaffolding — should surface RLA003 and RLA001 for all
///     missing localization entries.
/// </summary>
[RegisterCard(typeof(SampleCardPool))]
public class BypassesTemplate : CardModel;