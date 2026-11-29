using Content.Client.Actions;
using Content.Client.Ninja.UI;
using Content.Shared.Actions.Components;
using Content.Shared.Clothing;
using Content.Shared.Inventory;
using Content.Shared.Item.ItemToggle.Components;
using Content.Shared.Ninja.Components;
using Content.Shared.Ninja.Events;
using Content.Shared.Power.EntitySystems;
using Content.Shared.PowerCell;
using Content.Shared.Stealth;
using Content.Shared.Stealth.Components;
using Content.Shared.Timing;
using JetBrains.Annotations;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.Systems;

/// <summary>
/// Client controller for the STOLAS // SPIDER OS MK-IV suit terminal.
/// Reads live client ECS state into a single reused <see cref="NinjaSuitTelemetry"/>
/// snapshot every frame and dispatches suit actions via <see cref="ActionsSystem.TriggerAction"/>.
/// </summary>
[UsedImplicitly]
public sealed partial class NinjaSuitUiSystem : EntitySystem
{
    [Dependency] private IUserInterfaceManager _uiManager = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedBatterySystem _battery = default!;
    [Dependency] private PowerCellSystem _powerCell = default!;
    [Dependency] private SharedStealthSystem _stealth = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private UseDelaySystem _useDelay = default!;
    [Dependency] private ActionsSystem _actions = default!;

    private readonly NinjaSuitTelemetry _telemetry = new();

    private NinjaSuitWindow? _window;
    private EntityUid? _trackedSuit;
    private TimeSpan _lastOpenTick = TimeSpan.MinValue;

    /// <summary>
    /// Optional module-system hooks populated by Content.SIS.Client bridge so Content.Client
    /// stays decoupled from Content.SIS.Shared while displaying live module and health telemetry.
    /// </summary>
    public Action<EntityUid, EntityUid, NinjaSuitTelemetry>? PopulateModulesTelemetry;
    public Action<EntityUid, byte>? RequestInstallModule;
    public Action<EntityUid, byte>? RequestSetAutoDust;
    public Action<EntityUid, bool>? RequestSetAutoSmoke;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NinjaSuitComponent, OpenNinjaSuitUiEvent>(OnUiRequested);
        SubscribeLocalEvent<NinjaSuitComponent, ClothingGotUnequippedEvent>(OnSuitUnequipped);
        SubscribeLocalEvent<NinjaSuitComponent, EntityTerminatingEvent>(OnSuitTerminating);
        SubscribeLocalEvent<LocalPlayerDetachedEvent>(OnLocalPlayerDetached);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_window is not { IsOpen: true, Disposed: false } window || _trackedSuit is not { } suit)
            return;

        if (_playerManager.LocalEntity is not { } local ||
            !IsSuitEquippedByWearer(suit, local))
        {
            CloseAndReset();
            return;
        }

        RefreshTelemetry(suit, local, _telemetry);
        window.UpdateTelemetry(_telemetry);
    }

    public override void Shutdown()
    {
        CloseAndReset();
        base.Shutdown();
    }

    private void OnUiRequested(Entity<NinjaSuitComponent> ent, ref OpenNinjaSuitUiEvent args)
    {
        args.Handled = true;
        Open(ent);
    }

    private void OnSuitUnequipped(Entity<NinjaSuitComponent> ent, ref ClothingGotUnequippedEvent args)
    {
        if (ent.Owner == _trackedSuit)
            CloseAndReset();
    }

    private void OnSuitTerminating(Entity<NinjaSuitComponent> ent, ref EntityTerminatingEvent args)
    {
        if (ent.Owner == _trackedSuit)
            CloseAndReset();
    }

    private void OnLocalPlayerDetached(LocalPlayerDetachedEvent ev)
    {
        CloseAndReset();
    }

    private void OnWindowClosed()
    {
        // Window is already closing; unhook references cleanly without re-calling Close().
        if (_window is { Disposed: false } window)
        {
            window.OnClose -= OnWindowClosed;
            window.OnRecallKatanaPressed -= OnRecallKatanaPressed;
            window.OnEmpPressed -= OnEmpPressed;
            window.OnInstallModuleRequested -= OnInstallModuleRequested;
            window.OnAutoDustModeRequested -= OnAutoDustModeRequested;
            window.OnAutoSmokeToggled -= OnAutoSmokeToggled;
        }

        _window = null;
        _trackedSuit = null;
    }

    private void OnInstallModuleRequested(byte moduleId)
    {
        if (_trackedSuit is { } suit)
            RequestInstallModule?.Invoke(suit, moduleId);
    }

    private void OnAutoDustModeRequested(byte mode)
    {
        if (_trackedSuit is { } suit)
            RequestSetAutoDust?.Invoke(suit, mode);
    }

    private void OnAutoSmokeToggled(bool enabled)
    {
        if (_trackedSuit is { } suit)
            RequestSetAutoSmoke?.Invoke(suit, enabled);
    }

    private void OnRecallKatanaPressed()
    {
        if (_trackedSuit is not { } suit || !TryComp<NinjaSuitComponent>(suit, out var suitComp))
            return;

        TriggerSuitAction(suitComp.RecallKatanaActionEntity);
    }

    private void OnEmpPressed()
    {
        if (_trackedSuit is not { } suit || !TryComp<NinjaSuitComponent>(suit, out var suitComp))
            return;

        TriggerSuitAction(suitComp.EmpActionEntity);
    }

    private void CloseAndReset()
    {
        var window = _window;
        _window = null;
        _trackedSuit = null;

        if (window is { Disposed: false })
        {
            window.OnClose -= OnWindowClosed;
            window.OnRecallKatanaPressed -= OnRecallKatanaPressed;
            window.OnEmpPressed -= OnEmpPressed;
            window.OnInstallModuleRequested -= OnInstallModuleRequested;
            window.OnAutoDustModeRequested -= OnAutoDustModeRequested;
            window.OnAutoSmokeToggled -= OnAutoSmokeToggled;
            window.Close();
        }
    }

    /// <summary>
    /// Opens or focuses the diegetic terminal window for the locally worn ninja suit.
    /// </summary>
    public void Open(Entity<NinjaSuitComponent> suit)
    {
        if (_playerManager.LocalEntity is not { } local || !IsSuitEquippedByWearer(suit.Owner, local))
            return;

        var now = _timing.CurTime;
        if (_lastOpenTick == now)
            return;

        _lastOpenTick = now;

        if (_window is { Disposed: false } existing)
        {
            _trackedSuit = suit.Owner;
            RefreshTelemetry(suit.Owner, local, _telemetry);
            existing.UpdateTelemetry(_telemetry);
            existing.PlayBootIfFirstTime();

            if (existing.IsOpen)
            {
                existing.MoveToFront();
                return;
            }

            existing.OpenCentered();
            return;
        }

        var window = _uiManager.CreateWindow<NinjaSuitWindow>();
        window.OnClose += OnWindowClosed;
        window.OnRecallKatanaPressed += OnRecallKatanaPressed;
        window.OnEmpPressed += OnEmpPressed;
        window.OnInstallModuleRequested += OnInstallModuleRequested;
        window.OnAutoDustModeRequested += OnAutoDustModeRequested;
        window.OnAutoSmokeToggled += OnAutoSmokeToggled;

        _window = window;
        _trackedSuit = suit.Owner;

        RefreshTelemetry(suit.Owner, local, _telemetry);
        window.UpdateTelemetry(_telemetry);
        window.PlayBootIfFirstTime();
        window.OpenCentered();
    }

    private void TriggerSuitAction(EntityUid? actionUid)
    {
        if (actionUid == null || _trackedSuit is not { } suit || _playerManager.LocalEntity is not { } local)
            return;

        if (!IsSuitEquippedByWearer(suit, local))
            return;

        if (!TryComp<NinjaSuitComponent>(suit, out var suitComp))
            return;

        if (TryComp<UseDelayComponent>(suit, out var useDelay) &&
            _useDelay.IsDelayed((suit, useDelay), suitComp.DisableDelayId))
            return;

        var action = _actions.GetAction(actionUid, logError: false);
        if (action is not { } resolved)
            return;

        if (resolved.Comp.AttachedEntity != local || !resolved.Comp.Enabled)
            return;

        if (_actions.IsCooldownActive(resolved.Comp, _timing.CurTime))
            return;

        _actions.TriggerAction(resolved);
    }

    private void RefreshTelemetry(EntityUid suit, EntityUid wearer, NinjaSuitTelemetry dst)
    {
        dst.Reset();

        if (!TryComp<NinjaSuitComponent>(suit, out var suitComp))
            return;

        dst.SuitValid = true;
        dst.EmpChargeCost = suitComp.EmpCharge;
        dst.EmpRangeTiles = suitComp.EmpRange;
        dst.RecallChargeCost = suitComp.RecallCharge;

        var now = _timing.CurTime;

        if (TryComp<UseDelayComponent>(suit, out var useDelay) &&
            _useDelay.IsDelayed((suit, useDelay), suitComp.DisableDelayId))
        {
            dst.SuitDisabled = true;
            if (_useDelay.TryGetDelayInfo((suit, useDelay), out var delayInfo, suitComp.DisableDelayId))
                dst.DisableRemainingSeconds = MathF.Max(0f, (float) (delayInfo.EndTime - now).TotalSeconds);
        }

        if (_powerCell.TryGetBatteryFromSlot(suit, out var battery))
        {
            var batEnt = battery.Value;
            var cur = _battery.GetCharge((batEnt.Owner, batEnt.Comp));
            var max = MathF.Max(0f, batEnt.Comp.MaxCharge);

            dst.HasBattery = true;
            dst.CurrentCharge = cur;
            dst.MaxCharge = max;
            dst.ChargePercent = max > 0.001f ? Math.Clamp(cur / max * 100f, 0f, 100f) : 0f;
            dst.ChargeRate = batEnt.Comp.ChargeRate;

            if (suitComp.EmpCharge > 0.001f)
                dst.EmpPulsesAvailable = (int) MathF.Floor(cur / suitComp.EmpCharge);

            if (suitComp.RecallCharge > 0.001f)
                dst.RecallRangeTiles = (int) MathF.Floor(cur / suitComp.RecallCharge);
        }

        var toggleActive = TryComp<ItemToggleComponent>(suit, out var suitToggle) && suitToggle.Activated;
        if (TryComp<StealthComponent>(wearer, out var stealth))
        {
            dst.Visibility = Math.Clamp(_stealth.GetVisibility(wearer, stealth), 0f, 1f);
            dst.CloakActive = toggleActive || stealth.Enabled;
        }
        else
        {
            dst.Visibility = 1f;
            dst.CloakActive = toggleActive;
        }

        if (TryComp<SpaceNinjaComponent>(wearer, out var ninja))
        {
            dst.IsNinjaWearer = true;

            if (ninja.Katana is { } katana)
                dst.KatanaState = TerminatingOrDeleted(katana) ? KatanaLinkState.OutOfPvs : KatanaLinkState.Bound;
            else
                dst.KatanaState = KatanaLinkState.None;
        }

        if (_inventory.TryGetSlotEntity(wearer, "gloves", out var glovesUid) &&
            TryComp<NinjaGlovesComponent>(glovesUid.Value, out var glovesComp) &&
            (glovesComp.User == null || glovesComp.User == wearer))
        {
            var glovesOn = glovesComp.User == wearer &&
                           TryComp<ItemToggleComponent>(glovesUid.Value, out var glovesToggle) &&
                           glovesToggle.Activated;
            dst.GlovesState = glovesOn ? GlovesLinkState.Link : GlovesLinkState.Off;
        }
        else
        {
            dst.GlovesState = GlovesLinkState.None;
        }

        dst.RecallAction = BuildActionSnapshot(
            suitComp.RecallKatanaActionEntity,
            wearer,
            now,
            dst.HasBattery && dst.CurrentCharge >= suitComp.RecallCharge);

        dst.EmpAction = BuildActionSnapshot(
            suitComp.EmpActionEntity,
            wearer,
            now,
            dst.HasBattery && dst.CurrentCharge >= suitComp.EmpCharge);

        PopulateModulesTelemetry?.Invoke(suit, wearer, dst);
    }

    private ActionButtonSnapshot BuildActionSnapshot(
        EntityUid? actionUid,
        EntityUid wearer,
        TimeSpan now,
        bool hasEnoughCharge)
    {
        var snap = new ActionButtonSnapshot();
        if (actionUid == null)
            return snap;

        var action = _actions.GetAction(actionUid, logError: false);
        if (action is not { } resolved || resolved.Comp.AttachedEntity != wearer)
            return snap;

        snap.Granted = true;
        snap.Enabled = resolved.Comp.Enabled;
        snap.HasEnoughCharge = hasEnoughCharge;

        if (_actions.IsCooldownActive(resolved.Comp, now) && resolved.Comp.Cooldown is { } cd)
        {
            snap.OnCooldown = true;
            snap.CooldownRemaining = MathF.Max(0f, (float) (cd.End - now).TotalSeconds);
            snap.CooldownTotal = MathF.Max(0.01f, (float) (cd.End - cd.Start).TotalSeconds);
        }

        return snap;
    }

    private bool IsSuitEquippedByWearer(EntityUid suit, EntityUid wearer)
    {
        return !TerminatingOrDeleted(suit) &&
               Transform(suit).ParentUid == wearer &&
               _inventory.TryGetSlotEntity(wearer, "outerClothing", out var equippedSuit) &&
               equippedSuit == suit;
    }
}
