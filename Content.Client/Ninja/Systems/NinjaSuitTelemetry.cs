using Robust.Shared.Maths;

namespace Content.Client.Ninja.Systems;

/// <summary>
/// Tactical doctrine path for the STOLAS // SPIDER OS interface.
/// </summary>
public enum NinjaStance : byte
{
    Ghost = 0,
    Serpent = 1,
    Steel = 2,
}

/// <summary>
/// Canonical accent colors for each <see cref="NinjaStance"/>.
/// </summary>
public static class NinjaStancePalette
{
    public static readonly Color GhostAccent = Color.FromHex("#4ADE80");
    public static readonly Color SerpentAccent = Color.FromHex("#22D3EE");
    public static readonly Color SteelAccent = Color.FromHex("#FBBF24");

    public static Color GetAccent(NinjaStance stance)
    {
        return stance switch
        {
            NinjaStance.Serpent => SerpentAccent,
            NinjaStance.Steel => SteelAccent,
            _ => GhostAccent,
        };
    }

    public static string GetStanceLocKey(NinjaStance stance)
    {
        return stance switch
        {
            NinjaStance.Serpent => "ninja-ui-stance-serpent",
            NinjaStance.Steel => "ninja-ui-stance-steel",
            _ => "ninja-ui-stance-ghost",
        };
    }
}

/// <summary>
/// Live link state of the operative's cybernetic ninja gloves.
/// </summary>
public enum GlovesLinkState : byte
{
    None = 0,
    Off = 1,
    Link = 2,
}

/// <summary>
/// Live link state of the operative's quantum-bound energy katana.
/// </summary>
public enum KatanaLinkState : byte
{
    None = 0,
    OutOfPvs = 1,
    Bound = 2,
}

/// <summary>
/// Value-type snapshot of a suit-granted action entity (EMP or Katana Recall).
/// </summary>
public struct ActionButtonSnapshot
{
    public bool Granted;
    public bool Enabled;
    public bool OnCooldown;
    public float CooldownRemaining;
    public float CooldownTotal;
    public bool HasEnoughCharge;

    public readonly bool CanTrigger => Granted && Enabled && !OnCooldown && HasEnoughCharge;
}

/// <summary>
/// Mutable, reused client telemetry snapshot populated in-place every frame by
/// <see cref="NinjaSuitUiSystem"/> with zero heap allocations.
/// </summary>
public sealed class NinjaSuitTelemetry
{
    public const int TierCount = 5;

    public bool SuitValid;
    public bool IsNinjaWearer;
    public bool SuitDisabled;
    public float DisableRemainingSeconds;

    public bool HasBattery;
    public float CurrentCharge;
    public float MaxCharge;
    public float ChargePercent;
    public float ChargeRate;

    public bool CloakActive;
    public float Visibility;

    public GlovesLinkState GlovesState;
    public KatanaLinkState KatanaState;

    public int EmpPulsesAvailable;
    public float EmpChargeCost;
    public float EmpRangeTiles;

    public int RecallRangeTiles;
    public float RecallChargeCost;

    public ActionButtonSnapshot RecallAction;
    public ActionButtonSnapshot EmpAction;

    // Populated by SisNinjaUiBridgeSystem (Content.SIS.Client)
    public bool HasModulesData;
    public readonly byte[] TierModules = new byte[TierCount];
    public byte AutoDustMode;
    public bool AutoSmokeEnabled;
    public float CloakHeat;
    public int CocktailCharges;
    public int AdrenalineCharges;

    // Wearer Status Readout (Common module)
    public bool HasWearerHealth;
    public byte WearerMobState; // 0 = Alive, 1 = Crit, 2 = Dead
    public float TotalDamage;
    public float BruteDamage;
    public float BurnDamage;
    public float ToxinDamage;
    public float AirlossDamage;

    public void Reset()
    {
        SuitValid = false;
        IsNinjaWearer = false;
        SuitDisabled = false;
        DisableRemainingSeconds = 0f;

        HasBattery = false;
        CurrentCharge = 0f;
        MaxCharge = 0f;
        ChargePercent = 0f;
        ChargeRate = 0f;

        CloakActive = false;
        Visibility = 1f;

        GlovesState = GlovesLinkState.None;
        KatanaState = KatanaLinkState.None;

        EmpPulsesAvailable = 0;
        EmpChargeCost = 0f;
        EmpRangeTiles = 0f;

        RecallRangeTiles = 0;
        RecallChargeCost = 0f;

        RecallAction = default;
        EmpAction = default;

        HasModulesData = false;
        Array.Clear(TierModules, 0, TierCount);
        AutoDustMode = 0;
        AutoSmokeEnabled = true;
        CloakHeat = 0f;
        CocktailCharges = 0;
        AdrenalineCharges = 0;

        HasWearerHealth = false;
        WearerMobState = 0;
        TotalDamage = 0f;
        BruteDamage = 0f;
        BurnDamage = 0f;
        ToxinDamage = 0f;
        AirlossDamage = 0f;
    }
}
