// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.SIS.Shared.Ninja.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.SIS.Shared.Ninja.Components;

/// <summary>
/// Networked Spider Clan module loadout and runtime state attached automatically
/// to any suit carrying <c>NinjaSuitComponent</c>.
/// Enforces permanent 1-per-tier module installation and stores common module settings.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SisNinjaModulesComponent : Component
{
    [DataField, AutoNetworkedField]
    public SisNinjaModuleId Tier0 = SisNinjaModuleId.None;

    [DataField, AutoNetworkedField]
    public SisNinjaModuleId Tier1 = SisNinjaModuleId.None;

    [DataField, AutoNetworkedField]
    public SisNinjaModuleId Tier2 = SisNinjaModuleId.None;

    [DataField, AutoNetworkedField]
    public SisNinjaModuleId Tier3 = SisNinjaModuleId.None;

    [DataField, AutoNetworkedField]
    public SisNinjaModuleId Tier4 = SisNinjaModuleId.None;

    [DataField, AutoNetworkedField]
    public SisNinjaAutoDustMode AutoDustMode = SisNinjaAutoDustMode.Off;

    [DataField, AutoNetworkedField]
    public bool AutoSmokeEnabled = true;

    /// <summary>Thermal buildup (0..100) accumulated while Tier II Ghost invisibility cloak is active.</summary>
    [DataField, AutoNetworkedField]
    public float CloakHeat;

    /// <summary>Time accumulator for periodic thermal spark reveals when overheated.</summary>
    [DataField]
    public float CloakHeatSparkTimer;

    /// <summary>Remaining charges for Tier II Serpent Healing Cocktail.</summary>
    [DataField, AutoNetworkedField]
    public int CocktailCharges = 3;

    /// <summary>Remaining charges for Tier II Steel Adrenaline Boost.</summary>
    [DataField, AutoNetworkedField]
    public int AdrenalineCharges = 2;

    /// <summary>True once Auto-dust has already detonated for this suit.</summary>
    [DataField]
    public bool AutoDustTriggered;

    [DataField, AutoNetworkedField]
    public EntityUid? SmokeActionEntity;

    [DataField, AutoNetworkedField]
    public EntityUid? JohyoActionEntity;

    [DataField, AutoNetworkedField]
    public EntityUid? CocktailActionEntity;

    [DataField, AutoNetworkedField]
    public EntityUid? AdrenalineActionEntity;

    [DataField]
    public EntProtoId SmokeAction = "ActionSisSmokeScreen";

    [DataField]
    public EntProtoId JohyoAction = "ActionSisJohyo";

    [DataField]
    public EntProtoId CocktailAction = "ActionSisHealingCocktail";

    [DataField]
    public EntProtoId AdrenalineAction = "ActionSisAdrenalineBoost";

    [DataField]
    public float SmokeCharge = 45f;

    [DataField]
    public float AutoSmokeCharge = 12f;

    [DataField]
    public float JohyoCharge = 20f;

    [DataField]
    public float JohyoRange = 7f;

    [DataField]
    public float AdrenalineCharge = 30f;

    public SisNinjaModuleId GetTier(int tier)
    {
        return tier switch
        {
            0 => Tier0,
            1 => Tier1,
            2 => Tier2,
            3 => Tier3,
            4 => Tier4,
            _ => SisNinjaModuleId.None,
        };
    }

    public void SetTier(int tier, SisNinjaModuleId module)
    {
        switch (tier)
        {
            case 0:
                Tier0 = module;
                break;
            case 1:
                Tier1 = module;
                break;
            case 2:
                Tier2 = module;
                break;
            case 3:
                Tier3 = module;
                break;
            case 4:
                Tier4 = module;
                break;
        }
    }

    public bool HasModule(SisNinjaModuleId module)
    {
        if (module == SisNinjaModuleId.None)
            return false;

        return Tier0 == module ||
               Tier1 == module ||
               Tier2 == module ||
               Tier3 == module ||
               Tier4 == module;
    }

    public int InstalledCount()
    {
        var count = 0;
        if (Tier0 != SisNinjaModuleId.None) count++;
        if (Tier1 != SisNinjaModuleId.None) count++;
        if (Tier2 != SisNinjaModuleId.None) count++;
        if (Tier3 != SisNinjaModuleId.None) count++;
        if (Tier4 != SisNinjaModuleId.None) count++;
        return count;
    }
}
