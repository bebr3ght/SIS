// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Ninja.Systems;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.SIS.Shared.Ninja;
using Content.SIS.Shared.Ninja.Components;
using Content.SIS.Shared.Ninja.Events;

namespace Content.SIS.Client.Ninja.Systems;

/// <summary>
/// Client-side bridge connecting <see cref="NinjaSuitUiSystem"/> in <c>Content.Client</c>
/// with SIS networked module components/events in <c>Content.SIS.Shared</c>, avoiding cross-project
/// circular references while feeding real module &amp; Status Readout data into the UI.
/// </summary>
public sealed partial class SisNinjaUiBridgeSystem : EntitySystem
{
    [Dependency] private NinjaSuitUiSystem _suitUi = default!;
    [Dependency] private DamageableSystem _damageable = default!;

    public override void Initialize()
    {
        base.Initialize();

        _suitUi.PopulateModulesTelemetry = PopulateModules;
        _suitUi.RequestInstallModule = SendInstallModule;
        _suitUi.RequestSetAutoDust = SendAutoDust;
        _suitUi.RequestSetAutoSmoke = SendAutoSmoke;
    }

    public override void Shutdown()
    {
        _suitUi.PopulateModulesTelemetry = null;
        _suitUi.RequestInstallModule = null;
        _suitUi.RequestSetAutoDust = null;
        _suitUi.RequestSetAutoSmoke = null;

        base.Shutdown();
    }

    private void PopulateModules(EntityUid suit, EntityUid wearer, NinjaSuitTelemetry dst)
    {
        if (TryComp<SisNinjaModulesComponent>(suit, out var modComp))
        {
            dst.HasModulesData = true;
            dst.TierModules[0] = (byte) modComp.Tier0;
            dst.TierModules[1] = (byte) modComp.Tier1;
            dst.TierModules[2] = (byte) modComp.Tier2;
            dst.TierModules[3] = (byte) modComp.Tier3;
            dst.TierModules[4] = (byte) modComp.Tier4;
            dst.AutoDustMode = (byte) modComp.AutoDustMode;
            dst.AutoSmokeEnabled = modComp.AutoSmokeEnabled;
            dst.CloakHeat = modComp.CloakHeat;
            dst.CocktailCharges = modComp.CocktailCharges;
            dst.AdrenalineCharges = modComp.AdrenalineCharges;
        }

        if (TryComp<MobStateComponent>(wearer, out var mobState))
        {
            dst.HasWearerHealth = true;
            dst.WearerMobState = mobState.CurrentState switch
            {
                MobState.Critical => 1,
                MobState.Dead => 2,
                _ => 0,
            };
        }

        if (TryComp<DamageableComponent>(wearer, out var dmg))
        {
            dst.HasWearerHealth = true;
            dst.TotalDamage = _damageable.GetTotalDamage((wearer, dmg)).Float();

            var groups = _damageable.GetDamagePerGroup((wearer, dmg));
            if (groups.TryGetValue("Brute", out var brute))
                dst.BruteDamage = brute.Float();
            if (groups.TryGetValue("Burn", out var burn))
                dst.BurnDamage = burn.Float();
            if (groups.TryGetValue("Toxin", out var toxin))
                dst.ToxinDamage = toxin.Float();
            if (groups.TryGetValue("Airloss", out var airloss))
                dst.AirlossDamage = airloss.Float();
        }
    }

    private void SendInstallModule(EntityUid suit, byte moduleId)
    {
        if (!Exists(suit) || TerminatingOrDeleted(suit))
            return;

        RaiseNetworkEvent(new SisSelectNinjaModuleEvent(GetNetEntity(suit), (SisNinjaModuleId) moduleId));
    }

    private void SendAutoDust(EntityUid suit, byte mode)
    {
        if (!Exists(suit) || TerminatingOrDeleted(suit))
            return;

        RaiseNetworkEvent(new SisSetAutoDustModeEvent(GetNetEntity(suit), (SisNinjaAutoDustMode) mode));
    }

    private void SendAutoSmoke(EntityUid suit, bool enabled)
    {
        if (!Exists(suit) || TerminatingOrDeleted(suit))
            return;

        RaiseNetworkEvent(new SisSetAutoSmokeEvent(GetNetEntity(suit), enabled));
    }
}
