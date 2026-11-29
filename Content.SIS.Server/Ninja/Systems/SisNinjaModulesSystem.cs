// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Fluids.EntitySystems;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Clothing;
using Content.Shared.Clothing.Components;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.FixedPoint;
using Content.Shared.Gibbing;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Item.ItemToggle.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Ninja.Components;
using Content.Shared.Ninja.Systems;
using Content.Shared.Popups;
using Content.Shared.PowerCell;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.SIS.Shared.Ninja;
using Content.SIS.Shared.Ninja.Components;
using Content.SIS.Shared.Ninja.Events;

namespace Content.SIS.Server.Ninja.Systems;

/// <summary>
/// Server authority for Spider Clan exo-suit modules in <see cref="SisNinjaModulesComponent"/>:
/// - Automatically attaches to any <see cref="NinjaSuitComponent"/> on startup;
/// - Enforces permanent 1-per-tier selection and syncs granted suit actions;
/// - Implements Common modules (Auto-dust), Row I (Smoke Screen + Auto-Smoke, Jōhyō, Energy Shurikens),
///   Row II (Invisibility + thermal overheat, Healing Cocktail, Adrenaline Boost), and Row III EMP unlock.
/// </summary>
public sealed partial class SisNinjaModulesSystem : EntitySystem
{
    private const float CloakHeatRate = 5.5f;
    private const float CloakCoolRate = 9.0f;
    private const float CloakOverheatThreshold = 60f;
    private const string SmokeEntityProto = "Smoke";
    private const string SparksEntityProto = "EffectSparks";

    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedBloodstreamSystem _bloodstream = default!;
    [Dependency] private GibbingSystem _gibbing = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedSpaceNinjaSystem _ninja = default!;
    [Dependency] private SharedNinjaSuitSystem _ninjaSuit = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private PowerCellSystem _powerCell = default!;
    [Dependency] private SmokeSystem _smoke = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private readonly HashSet<Entity<MobStateComponent>> _mobQueryBuf = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NinjaSuitComponent, ComponentStartup>(OnSuitStartup);
        SubscribeLocalEvent<SisNinjaModulesComponent, ClothingGotEquippedEvent>(
            OnSuitEquipped,
            after: [typeof(SharedNinjaSuitSystem), typeof(ToggleClothingSystem), typeof(SharedItemCreatorSystem)]);
        SubscribeLocalEvent<SisNinjaModulesComponent, ClothingGotUnequippedEvent>(OnSuitUnequipped);
        SubscribeLocalEvent<SisNinjaModulesComponent, ItemToggledEvent>(OnSuitToggled);

        SubscribeLocalEvent<SisNinjaModulesComponent, SisSmokeScreenActionEvent>(OnSmokeAction);
        SubscribeLocalEvent<SisNinjaModulesComponent, SisJohyoActionEvent>(OnJohyoAction);
        SubscribeLocalEvent<SisNinjaModulesComponent, SisHealingCocktailActionEvent>(OnCocktailAction);
        SubscribeLocalEvent<SisNinjaModulesComponent, SisAdrenalineBoostActionEvent>(OnAdrenalineAction);

        SubscribeLocalEvent<MobStateChangedEvent>(OnMobStateChanged);

        SubscribeNetworkEvent<SisSelectNinjaModuleEvent>(OnSelectModule);
        SubscribeNetworkEvent<SisSetAutoDustModeEvent>(OnSetAutoDustMode);
        SubscribeNetworkEvent<SisSetAutoSmokeEvent>(OnSetAutoSmoke);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<SisNinjaModulesComponent, NinjaSuitComponent, ItemToggleComponent>();
        while (query.MoveNext(out var suitUid, out var modComp, out _, out var toggle))
        {
            if (!modComp.HasModule(SisNinjaModuleId.Invisibility))
                continue;

            if (toggle.Activated)
            {
                var prevHeat = modComp.CloakHeat;
                modComp.CloakHeat = MathF.Min(100f, modComp.CloakHeat + CloakHeatRate * frameTime);

                if (modComp.CloakHeat >= CloakOverheatThreshold)
                {
                    modComp.CloakHeatSparkTimer += frameTime;
                    var interval = Math.Clamp(3.2f - (modComp.CloakHeat - CloakOverheatThreshold) * 0.045f, 1.0f, 3.2f);
                    if (modComp.CloakHeatSparkTimer >= interval)
                    {
                        modComp.CloakHeatSparkTimer = 0f;
                        var wearer = Transform(suitUid).ParentUid;
                        var coords = Transform(wearer.Valid ? wearer : suitUid).Coordinates;
                        Spawn(SparksEntityProto, coords);

                        if (wearer.Valid && HasComp<MobStateComponent>(wearer))
                            _popup.PopupEntity(Loc.GetString("sis-ninja-cloak-overheat"), wearer, wearer, PopupType.MediumCaution);
                    }
                }

                if (MathF.Abs(modComp.CloakHeat - prevHeat) > 0.25f)
                    Dirty(suitUid, modComp);
            }
            else if (modComp.CloakHeat > 0f)
            {
                modComp.CloakHeat = MathF.Max(0f, modComp.CloakHeat - CloakCoolRate * frameTime);
                modComp.CloakHeatSparkTimer = 0f;
                if (modComp.CloakHeat <= 0.01f)
                {
                    modComp.CloakHeat = 0f;
                    Dirty(suitUid, modComp);
                }
            }
        }
    }

    private void OnSuitStartup(Entity<NinjaSuitComponent> ent, ref ComponentStartup args)
    {
        var modComp = EnsureComp<SisNinjaModulesComponent>(ent.Owner);
        EnsureServerActions(ent.Owner, modComp);
    }

    private void OnSuitEquipped(Entity<SisNinjaModulesComponent> ent, ref ClothingGotEquippedEvent args)
    {
        EnsureServerActions(ent.Owner, ent.Comp);
        SyncWearerActions(ent.Owner, ent.Comp, args.Wearer);
    }

    private void OnSuitUnequipped(Entity<SisNinjaModulesComponent> ent, ref ClothingGotUnequippedEvent args)
    {
        ent.Comp.CloakHeat = 0f;
        ent.Comp.CloakHeatSparkTimer = 0f;
        Dirty(ent.Owner, ent.Comp);
    }

    private void OnSuitToggled(Entity<SisNinjaModulesComponent> ent, ref ItemToggledEvent args)
    {
        if (!args.Activated || args.User is not { } user)
            return;

        if (ent.Comp.HasModule(SisNinjaModuleId.SmokeScreen) && ent.Comp.AutoSmokeEnabled)
            TryDeploySmoke(ent.Owner, ent.Comp, user, ent.Comp.AutoSmokeCharge, duration: 6f, spreadAmount: 8);
    }

    private void EnsureServerActions(EntityUid suitUid, SisNinjaModulesComponent modComp)
    {
        var changed = false;
        changed |= _actionContainer.EnsureAction(suitUid, ref modComp.SmokeActionEntity, modComp.SmokeAction);
        changed |= _actionContainer.EnsureAction(suitUid, ref modComp.JohyoActionEntity, modComp.JohyoAction);
        changed |= _actionContainer.EnsureAction(suitUid, ref modComp.CocktailActionEntity, modComp.CocktailAction);
        changed |= _actionContainer.EnsureAction(suitUid, ref modComp.AdrenalineActionEntity, modComp.AdrenalineAction);

        if (changed)
            Dirty(suitUid, modComp);
    }

    private void SyncWearerActions(EntityUid suitUid, SisNinjaModulesComponent modComp, EntityUid wearer)
    {
        if (!IsSuitEquippedBy(suitUid, wearer))
            return;

        var isNinja = _ninja.IsNinja(wearer);

        if (TryComp<ToggleClothingComponent>(suitUid, out var toggleComp))
            SyncSuitAction(wearer, suitUid, toggleComp.ActionEntity, isNinja && modComp.HasModule(SisNinjaModuleId.Invisibility));

        if (TryComp<ItemCreatorComponent>(suitUid, out var creatorComp))
            SyncSuitAction(wearer, suitUid, creatorComp.ActionEntity, isNinja && modComp.HasModule(SisNinjaModuleId.EnergyShurikens));

        if (TryComp<NinjaSuitComponent>(suitUid, out var suitComp))
            SyncSuitAction(wearer, suitUid, suitComp.EmpActionEntity, isNinja && modComp.HasModule(SisNinjaModuleId.EmpBurst));

        SyncSuitAction(wearer, suitUid, modComp.SmokeActionEntity, isNinja && modComp.HasModule(SisNinjaModuleId.SmokeScreen));
        SyncSuitAction(wearer, suitUid, modComp.JohyoActionEntity, isNinja && modComp.HasModule(SisNinjaModuleId.Johyo));
        SyncSuitAction(wearer, suitUid, modComp.CocktailActionEntity, isNinja && modComp.HasModule(SisNinjaModuleId.HealingCocktail));
        SyncSuitAction(wearer, suitUid, modComp.AdrenalineActionEntity, isNinja && modComp.HasModule(SisNinjaModuleId.AdrenalineBoost));
    }

    private void SyncSuitAction(EntityUid wearer, EntityUid suitUid, EntityUid? actionUid, bool unlocked)
    {
        if (actionUid is not { } uid || !TryComp<ActionComponent>(uid, out var actComp))
            return;

        if (unlocked)
        {
            if (actComp.AttachedEntity != wearer)
                _actions.GrantContainedAction(wearer, suitUid, uid);
        }
        else if (actComp.AttachedEntity == wearer)
        {
            _actions.RemoveAction(wearer, uid);
        }
    }

    private void OnSelectModule(SisSelectNinjaModuleEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } user)
            return;

        var suitUid = GetEntity(msg.Suit);
        if (!TryGetAuthorizedSuit(suitUid, user, out _, out var modComp))
            return;

        if (!SisNinjaModuleCatalog.TryGetInfo(msg.Module, out var info) || !info.Implemented)
            return;

        // Permanent 1-per-tier constraint: reject if any module was already locked in for this tier.
        if (modComp.GetTier(info.Tier) != SisNinjaModuleId.None)
            return;

        modComp.SetTier(info.Tier, msg.Module);
        Dirty(suitUid, modComp);

        EnsureServerActions(suitUid, modComp);
        SyncWearerActions(suitUid, modComp, user);
    }

    private void OnSetAutoDustMode(SisSetAutoDustModeEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } user)
            return;

        var suitUid = GetEntity(msg.Suit);
        if (!TryGetAuthorizedSuit(suitUid, user, out _, out var modComp))
            return;

        if (!Enum.IsDefined(msg.Mode))
            return;

        modComp.AutoDustMode = msg.Mode;
        Dirty(suitUid, modComp);
    }

    private void OnSetAutoSmoke(SisSetAutoSmokeEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } user)
            return;

        var suitUid = GetEntity(msg.Suit);
        if (!TryGetAuthorizedSuit(suitUid, user, out _, out var modComp))
            return;

        modComp.AutoSmokeEnabled = msg.Enabled;
        Dirty(suitUid, modComp);
    }

    private void OnSmokeAction(Entity<SisNinjaModulesComponent> ent, ref SisSmokeScreenActionEvent args)
    {
        var user = args.Performer;
        if (!TryValidateActionExecution(ent.Owner, ent.Comp, user, SisNinjaModuleId.SmokeScreen))
            return;

        if (TryDeploySmoke(ent.Owner, ent.Comp, user, ent.Comp.SmokeCharge, duration: 10f, spreadAmount: 18))
            args.Handled = true;
    }

    private bool TryDeploySmoke(
        EntityUid suitUid,
        SisNinjaModulesComponent modComp,
        EntityUid user,
        float chargeCost,
        float duration,
        int spreadAmount)
    {
        if (!_powerCell.TryUseCharge(suitUid, chargeCost, user))
        {
            _popup.PopupEntity(Loc.GetString("ninja-no-power"), user, user);
            return false;
        }

        var smokeUid = Spawn(SmokeEntityProto, Transform(user).Coordinates);
        if (TryComp<SmokeComponent>(smokeUid, out var smokeComp))
            _smoke.StartSmoke(smokeUid, new Solution(), duration, spreadAmount, smokeComp);

        return true;
    }

    private void OnJohyoAction(Entity<SisNinjaModulesComponent> ent, ref SisJohyoActionEvent args)
    {
        var user = args.Performer;
        if (!TryValidateActionExecution(ent.Owner, ent.Comp, user, SisNinjaModuleId.Johyo))
            return;

        var target = FindJohyoTarget(args.Entity, args.Target, user);
        if (target == null)
        {
            _popup.PopupEntity(Loc.GetString("sis-ninja-johyo-no-target"), user, user);
            return;
        }

        if (!_interaction.InRangeUnobstructed(user, target.Value, ent.Comp.JohyoRange))
        {
            _popup.PopupEntity(Loc.GetString("sis-ninja-johyo-blocked"), user, user);
            return;
        }

        if (!_powerCell.TryUseCharge(ent.Owner, ent.Comp.JohyoCharge, user))
        {
            _popup.PopupEntity(Loc.GetString("ninja-no-power"), user, user);
            return;
        }

        _throwing.TryThrow(
            target.Value,
            Transform(user).Coordinates,
            baseThrowSpeed: 14f,
            user: user,
            pushbackRatio: 0f,
            recoil: false);

        _stun.TryKnockdown(target.Value, TimeSpan.FromSeconds(1.8));
        args.Handled = true;
    }

    private EntityUid? FindJohyoTarget(EntityUid? directEntity, Robust.Shared.Map.EntityCoordinates targetCoords, EntityUid user)
    {
        if (directEntity is { } clicked &&
            clicked != user &&
            HasComp<MobStateComponent>(clicked) &&
            !TerminatingOrDeleted(clicked))
        {
            return clicked;
        }

        _mobQueryBuf.Clear();
        _lookup.GetEntitiesInRange(targetCoords, 1.35f, _mobQueryBuf);

        EntityUid? best = null;
        var bestDistSq = float.MaxValue;
        var targetMap = _transform.ToMapCoordinates(targetCoords);

        foreach (var candidate in _mobQueryBuf)
        {
            if (candidate.Owner == user || TerminatingOrDeleted(candidate.Owner))
                continue;

            var candMap = _transform.GetMapCoordinates(candidate.Owner);
            if (candMap.MapId != targetMap.MapId)
                continue;

            var distSq = (candMap.Position - targetMap.Position).LengthSquared();
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = candidate.Owner;
            }
        }

        return best;
    }

    private void OnCocktailAction(Entity<SisNinjaModulesComponent> ent, ref SisHealingCocktailActionEvent args)
    {
        var user = args.Performer;
        if (!TryValidateActionExecution(ent.Owner, ent.Comp, user, SisNinjaModuleId.HealingCocktail))
            return;

        if (ent.Comp.CocktailCharges <= 0)
        {
            _popup.PopupEntity(Loc.GetString("sis-ninja-no-charges"), user, user);
            return;
        }

        var sol = new Solution("SisChiyurizine", FixedPoint2.New(12));
        if (!_bloodstream.TryAddToBloodstream(user, sol))
            return;

        ent.Comp.CocktailCharges--;
        Dirty(ent.Owner, ent.Comp);
        _popup.PopupEntity(Loc.GetString("sis-ninja-cocktail-injected", ("left", ent.Comp.CocktailCharges)), user, user);
        args.Handled = true;
    }

    private void OnAdrenalineAction(Entity<SisNinjaModulesComponent> ent, ref SisAdrenalineBoostActionEvent args)
    {
        var user = args.Performer;
        if (!TryValidateActionExecution(ent.Owner, ent.Comp, user, SisNinjaModuleId.AdrenalineBoost))
            return;

        if (ent.Comp.AdrenalineCharges <= 0)
        {
            _popup.PopupEntity(Loc.GetString("sis-ninja-no-charges"), user, user);
            return;
        }

        if (!_powerCell.TryUseCharge(ent.Owner, ent.Comp.AdrenalineCharge, user))
        {
            _popup.PopupEntity(Loc.GetString("ninja-no-power"), user, user);
            return;
        }

        var sol = new Solution("SisNinjaAdrenaline", FixedPoint2.New(15));
        if (!_bloodstream.TryAddToBloodstream(user, sol))
            return;

        ent.Comp.AdrenalineCharges--;
        Dirty(ent.Owner, ent.Comp);
        _popup.PopupEntity(Loc.GetString("sis-ninja-adrenaline-injected", ("left", ent.Comp.AdrenalineCharges)), user, user);
        args.Handled = true;
    }

    private void OnMobStateChanged(MobStateChangedEvent args)
    {
        var mob = args.Target;
        if (!_inventory.TryGetSlotEntity(mob, "outerClothing", out var suitUid))
            return;

        if (!TryComp<SisNinjaModulesComponent>(suitUid.Value, out var modComp) ||
            modComp.AutoDustTriggered ||
            !HasComp<NinjaSuitComponent>(suitUid.Value))
        {
            return;
        }

        var shouldTrigger =
            (modComp.AutoDustMode == SisNinjaAutoDustMode.OnCrit && args.NewMobState == MobState.Critical) ||
            (modComp.AutoDustMode == SisNinjaAutoDustMode.OnDeath && args.NewMobState == MobState.Dead);

        if (!shouldTrigger)
            return;

        modComp.AutoDustTriggered = true;
        var coords = Transform(mob).Coordinates;
        Spawn(SparksEntityProto, coords);

        // Sterilize Spider Clan equipment so zero syndicate technology survives on the floor.
        if (_inventory.TryGetSlotEntity(mob, "gloves", out var glovesUid) &&
            HasComp<NinjaGlovesComponent>(glovesUid.Value))
        {
            QueueDel(glovesUid.Value);
        }

        if (TryComp<SpaceNinjaComponent>(mob, out var ninja) &&
            ninja.Katana is { } katana &&
            !TerminatingOrDeleted(katana))
        {
            QueueDel(katana);
        }

        QueueDel(suitUid.Value);
        _gibbing.Gib(mob, dropGiblets: false);
    }

    private bool TryValidateActionExecution(
        EntityUid suitUid,
        SisNinjaModulesComponent modComp,
        EntityUid wearer,
        SisNinjaModuleId requiredModule)
    {
        if (!TryComp<NinjaSuitComponent>(suitUid, out var suitComp))
            return false;

        if (!IsSuitEquippedBy(suitUid, wearer) || !_ninja.IsNinja(wearer))
            return false;

        if (!modComp.HasModule(requiredModule))
            return false;

        if (_ninjaSuit.IsDisabled((suitUid, suitComp, null)))
        {
            _popup.PopupEntity(Loc.GetString("ninja-suit-cooldown"), wearer, wearer, PopupType.Medium);
            return false;
        }

        return true;
    }

    private bool TryGetAuthorizedSuit(
        EntityUid suitUid,
        EntityUid wearer,
        out NinjaSuitComponent suitComp,
        out SisNinjaModulesComponent modComp)
    {
        suitComp = default!;
        modComp = default!;

        if (TerminatingOrDeleted(suitUid) ||
            !TryComp(suitUid, out suitComp!) ||
            !TryComp(suitUid, out modComp!))
        {
            return false;
        }

        return IsSuitEquippedBy(suitUid, wearer);
    }

    private bool IsSuitEquippedBy(EntityUid suitUid, EntityUid wearer)
    {
        return !TerminatingOrDeleted(suitUid) &&
               Transform(suitUid).ParentUid == wearer &&
               _inventory.TryGetSlotEntity(wearer, "outerClothing", out var equippedSuit) &&
               equippedSuit == suitUid;
    }
}
