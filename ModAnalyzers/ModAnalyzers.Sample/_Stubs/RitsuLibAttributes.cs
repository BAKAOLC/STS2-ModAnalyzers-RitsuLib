// Minimal stand-ins for the STS2-RitsuLib [Register*] auto-registration attributes.

using System;

namespace STS2RitsuLib.Interop.AutoRegistration;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterCardAttribute : Attribute
{
    public RegisterCardAttribute(Type cardPoolType)
    {
        CardPoolType = cardPoolType;
    }

    public Type CardPoolType { get; }
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterPotionAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterRelicAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterPowerAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterOrbAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterActAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterMonsterAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterCharacterAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterEnchantmentAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterAfflictionAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterAchievementAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterSingletonAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterSharedEventAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterActEventAttribute : Attribute
{
    public RegisterActEventAttribute(Type actType)
    {
        ActType = actType;
    }

    public Type ActType { get; }
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterSharedAncientAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterActAncientAttribute : Attribute
{
    public RegisterActAncientAttribute(Type actType)
    {
        ActType = actType;
    }

    public Type ActType { get; }
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterGlobalEncounterAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterActEncounterAttribute : Attribute
{
    public RegisterActEncounterAttribute(Type actType)
    {
        ActType = actType;
    }

    public Type ActType { get; }
}