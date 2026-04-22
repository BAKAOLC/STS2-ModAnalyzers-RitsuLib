using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;

namespace ModAnalyzers.Sample.Characters;

/// <summary>
///     Fully compliant character. The localization file <c>characters.json</c> contains the
///     <c>title</c> and <c>description</c> entries under the
///     <c>STS2_SAMPLE_CHARACTER_SAMPLE_HERO</c> stem.
/// </summary>
[RegisterCharacter]
public class SampleHero : ModCharacterTemplate;