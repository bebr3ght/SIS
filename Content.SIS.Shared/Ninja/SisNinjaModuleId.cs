// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.SIS.Shared.Ninja;

/// <summary>
/// Tactical doctrine path for the 5-tier Spider Clan exo-suit module matrix.
/// </summary>
public enum SisNinjaPath : byte
{
    Ghost = 0,
    Serpent = 1,
    Steel = 2,
}

/// <summary>
/// Automatic bio-data sterilization trigger for the common Auto-dust suit module.
/// </summary>
public enum SisNinjaAutoDustMode : byte
{
    Off = 0,
    OnCrit = 1,
    OnDeath = 2,
}

/// <summary>
/// All 15 specialized Spider Clan exo-suit modules (5 tiers x 3 paths).
/// Exactly one module per tier can be permanently locked in during a round.
/// </summary>
public enum SisNinjaModuleId : byte
{
    None = 0,

    // Tier I (Row 0)
    SmokeScreen = 1,
    Johyo = 2,
    EnergyShurikens = 3,

    // Tier II (Row 1)
    Invisibility = 4,
    HealingCocktail = 5,
    AdrenalineBoost = 6,

    // Tier III (Row 2)
    EnergyClones = 7,
    EmergencyTeleport = 8,
    EmpBurst = 9,

    // Tier IV (Row 3)
    Chameleon = 10,
    ElectroCaltrops = 11,
    EnergyNet = 12,

    // Tier V (Row 4)
    SpiritForm = 13,
    SecondChance = 14,
    CreepingWidow = 15,
}

/// <summary>
/// Immutable metadata descriptor for a <see cref="SisNinjaModuleId"/>.
/// </summary>
public readonly record struct SisNinjaModuleInfo(
    SisNinjaModuleId Id,
    int Tier,
    SisNinjaPath Path,
    bool Implemented,
    float EnergyCost,
    float CooldownSec,
    string IconName);

/// <summary>
/// Canonical catalog mapping the 5 tiers x 3 paths of Spider Clan exo-suit modules.
/// </summary>
public static class SisNinjaModuleCatalog
{
    public const int TierCount = 5;
    public const int PathCount = 3;
    public const int TotalModules = TierCount * PathCount;

    private static readonly SisNinjaModuleInfo[] Entries =
    [
        // Tier I (Row 0)
        new(SisNinjaModuleId.SmokeScreen, 0, SisNinjaPath.Ghost, true, 45f, 3f, "burn"),
        new(SisNinjaModuleId.Johyo, 0, SisNinjaPath.Serpent, true, 20f, 5f, "anchor"),
        new(SisNinjaModuleId.EnergyShurikens, 0, SisNinjaPath.Steel, true, 14.4f, 0.5f, "smite"),

        // Tier II (Row 1)
        new(SisNinjaModuleId.Invisibility, 1, SisNinjaPath.Ghost, true, 3.6f, 15f, "human-head-mask"),
        new(SisNinjaModuleId.HealingCocktail, 1, SisNinjaPath.Serpent, true, 0f, 4f, "drop"),
        new(SisNinjaModuleId.AdrenalineBoost, 1, SisNinjaPath.Steel, true, 30f, 10f, "zap"),

        // Tier III (Row 2)
        new(SisNinjaModuleId.EnergyClones, 2, SisNinjaPath.Ghost, false, 160f, 8f, "human-head-eyes"),
        new(SisNinjaModuleId.EmergencyTeleport, 2, SisNinjaPath.Serpent, false, 60f, 3f, "clock"),
        new(SisNinjaModuleId.EmpBurst, 2, SisNinjaPath.Steel, true, 300f, 4f, "signal"),

        // Tier IV (Row 3)
        new(SisNinjaModuleId.Chameleon, 3, SisNinjaPath.Ghost, false, 0f, 5f, "outfit"),
        new(SisNinjaModuleId.ElectroCaltrops, 3, SisNinjaPath.Serpent, false, 55f, 1f, "light"),
        new(SisNinjaModuleId.EnergyNet, 3, SisNinjaPath.Steel, false, 150f, 6f, "unlock-green"),

        // Tier V (Row 4)
        new(SisNinjaModuleId.SpiritForm, 4, SisNinjaPath.Ghost, false, 0f, 25f, "snow"),
        new(SisNinjaModuleId.SecondChance, 4, SisNinjaPath.Serpent, false, 0f, 0f, "light"),
        new(SisNinjaModuleId.CreepingWidow, 4, SisNinjaPath.Steel, false, 0f, 12f, "settings"),
    ];

    public static IReadOnlyList<SisNinjaModuleInfo> All => Entries;

    public static bool TryGetInfo(SisNinjaModuleId id, out SisNinjaModuleInfo info)
    {
        var idx = (int) id - 1;
        if (idx >= 0 && idx < Entries.Length)
        {
            info = Entries[idx];
            return true;
        }

        info = default;
        return false;
    }

    public static SisNinjaModuleInfo GetCell(int tier, SisNinjaPath path)
    {
        if (tier < 0 || tier >= TierCount)
            throw new ArgumentOutOfRangeException(nameof(tier));

        var idx = tier * PathCount + (int) path;
        return Entries[idx];
    }
}
