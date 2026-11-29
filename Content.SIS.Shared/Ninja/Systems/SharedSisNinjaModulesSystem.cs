// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Content.Shared.Clothing.Components;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Item.ItemToggle.Components;
using Content.Shared.Ninja.Components;
using Content.Shared.Ninja.Systems;
using Content.SIS.Shared.Ninja.Components;

namespace Content.SIS.Shared.Ninja.Systems;

/// <summary>
/// Shared prediction &amp; action-gating rules for <see cref="SisNinjaModulesComponent"/>:
/// hides/blocks base Cloak, Throwing Stars, and EMP actions until unlocked via the
/// permanent 1-per-tier module selection, and grants unlocked SIS module actions on equip.
/// </summary>
public sealed partial class SharedSisNinjaModulesSystem : EntitySystem
{
    [Dependency] private SharedSpaceNinjaSystem _ninja = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SisNinjaModulesComponent, ToggleClothingCheckEvent>(OnCloakCheck);
        SubscribeLocalEvent<SisNinjaModulesComponent, ItemToggleActivateAttemptEvent>(OnActivateAttempt);
        SubscribeLocalEvent<SisNinjaModulesComponent, CheckItemCreatorEvent>(OnStarCheck);
        SubscribeLocalEvent<SisNinjaModulesComponent, CreateItemAttemptEvent>(OnStarAttempt);
        SubscribeLocalEvent<SisNinjaModulesComponent, GetItemActionsEvent>(
            OnGetItemActions,
            after: [typeof(SharedNinjaSuitSystem), typeof(ToggleClothingSystem), typeof(SharedItemCreatorSystem)]);
    }

    private void OnCloakCheck(Entity<SisNinjaModulesComponent> ent, ref ToggleClothingCheckEvent args)
    {
        if (!ent.Comp.HasModule(SisNinjaModuleId.Invisibility))
            args.Cancelled = true;
    }

    private void OnActivateAttempt(Entity<SisNinjaModulesComponent> ent, ref ItemToggleActivateAttemptEvent args)
    {
        if (!ent.Comp.HasModule(SisNinjaModuleId.Invisibility))
            args.Cancelled = true;
    }

    private void OnStarCheck(Entity<SisNinjaModulesComponent> ent, ref CheckItemCreatorEvent args)
    {
        if (!ent.Comp.HasModule(SisNinjaModuleId.EnergyShurikens))
            args.Cancelled = true;
    }

    private void OnStarAttempt(Entity<SisNinjaModulesComponent> ent, ref CreateItemAttemptEvent args)
    {
        if (!ent.Comp.HasModule(SisNinjaModuleId.EnergyShurikens))
            args.Cancelled = true;
    }

    private void OnGetItemActions(Entity<SisNinjaModulesComponent> ent, ref GetItemActionsEvent args)
    {
        var comp = ent.Comp;

        if (TryComp<NinjaSuitComponent>(ent.Owner, out var suitComp) &&
            !comp.HasModule(SisNinjaModuleId.EmpBurst) &&
            suitComp.EmpActionEntity is { } empAct)
        {
            args.Actions.Remove(empAct);
        }

        if (args.InHands || !_ninja.IsNinja(args.User))
            return;

        if (comp.HasModule(SisNinjaModuleId.SmokeScreen))
            args.AddAction(comp.SmokeActionEntity);

        if (comp.HasModule(SisNinjaModuleId.Johyo))
            args.AddAction(comp.JohyoActionEntity);

        if (comp.HasModule(SisNinjaModuleId.HealingCocktail))
            args.AddAction(comp.CocktailActionEntity);

        if (comp.HasModule(SisNinjaModuleId.AdrenalineBoost))
            args.AddAction(comp.AdrenalineActionEntity);
    }
}
