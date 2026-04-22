// Minimal stand-ins for the STS2-RitsuLib Mod*Template scaffolding base classes.

using MegaCrit.Sts2.Core.Models;

namespace STS2RitsuLib.Scaffolding.Content
{
    public abstract class ModCardTemplate : CardModel;

    public abstract class ModPotionTemplate : PotionModel;

    public abstract class ModRelicTemplate : RelicModel;

    public abstract class ModPowerTemplate : PowerModel;

    public abstract class ModOrbTemplate : OrbModel;

    public abstract class ModActTemplate : ActModel;

    public abstract class ModMonsterTemplate : MonsterModel;

    public abstract class ModEnchantmentTemplate : EnchantmentModel;

    public abstract class ModAfflictionTemplate : AfflictionModel;

    public abstract class ModEventTemplate : EventModel;

    public abstract class ModAncientEventTemplate : AncientEventModel;

    public abstract class ModEncounterTemplate : EncounterModel;
}

namespace STS2RitsuLib.Scaffolding.Characters
{
    public abstract class ModCharacterTemplate : CharacterModel;

    public abstract class ModCharacterTemplate<TCardPool, TRelicPool, TPotionPool> : ModCharacterTemplate;
}