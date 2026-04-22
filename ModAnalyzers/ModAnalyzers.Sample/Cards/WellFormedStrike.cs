using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ModAnalyzers.Sample.Cards;

/// <summary>
///     A fully compliant card:
///     <list type="bullet">
///         <item>Inherits <see cref="ModCardTemplate" /> (satisfies RLA003).</item>
///         <item>Carries a <see cref="RegisterCardAttribute" /> (satisfies RLA004).</item>
///         <item>
///             All required localization keys are present in
///             <c>localization/eng/cards.json</c> under the
///             <c>STS2_SAMPLE_CARD_WELL_FORMED_STRIKE</c> stem (satisfies RLA001).
///         </item>
///     </list>
/// </summary>
[RegisterCard(typeof(SampleCardPool))]
public class WellFormedStrike : ModCardTemplate;

public class SampleCardPool;