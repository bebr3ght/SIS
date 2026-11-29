#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Client.Actions;
using Content.Client.Ninja.Systems;
using Content.Client.Ninja.UI;
using Content.Client.Ninja.UI.Controls;
using Content.Client.Ninja.UI.Views;
using Content.Shared.Actions.Components;
using Content.Shared.Clothing.Components;
using Content.Shared.Inventory;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Ninja.Components;
using Content.Shared.Ninja.Events;
using Content.Shared.Power.Components;
using Content.Shared.Power.EntitySystems;
using Content.Shared.PowerCell;
using Content.Shared.Stealth.Components;
using Content.SIS.Shared.Ninja;
using Content.SIS.Shared.Ninja.Components;
using Content.SIS.Shared.Ninja.Events;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;
using Robust.Shared.Input;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests.Ninja;

public sealed class NinjaSuitUiTest : Interaction.InteractionTest
{
    private const string SuitProto = "ClothingOuterSuitSpaceNinja";
    private const string GlovesProto = "ClothingHandsGlovesSpaceNinja";
    private const string KatanaProto = "EnergyKatana";
    private const string BatteryProto = "PowerCellSmall";

    protected override string PlayerPrototype => "MobHuman";

    [Test]
    public async Task SuitUiFullFlowTest()
    {
        var invSys = SEntMan.System<InventorySystem>();
        var toggleSys = SEntMan.System<ItemToggleSystem>();
        var powerCellSys = SEntMan.System<PowerCellSystem>();
        var batterySys = SEntMan.System<SharedBatterySystem>();
        var xformSys = SEntMan.System<SharedTransformSystem>();

        EntityUid sSuit = default;
        EntityUid sGloves = default;
        EntityUid sKatana = default;
        EntityUid sSuitBattery = default;

        // 1. Equip ninja suit, gloves, and katana on Server -> SisNinjaModulesComponent auto-attaches and locks base Cloak/EMP/Stars
        await Server.WaitPost(() =>
        {
            SEntMan.EnsureComponent<SpaceNinjaComponent>(SPlayer);

            var pCoords = SEntMan.GetCoordinates(PlayerCoords);
            sSuit = SEntMan.SpawnEntity(SuitProto, pCoords);
            sGloves = SEntMan.SpawnEntity(GlovesProto, pCoords);
            sKatana = SEntMan.SpawnEntity(KatanaProto, pCoords);

            Assert.That(invSys.TryEquip(SPlayer, sSuit, "outerClothing", force: true), Is.True);
            Assert.That(invSys.TryEquip(SPlayer, sGloves, "gloves", force: true), Is.True);
            Assert.That(invSys.TryEquip(SPlayer, sKatana, "belt", force: true), Is.True);

            Assert.That(powerCellSys.TryGetBatteryFromSlot(sSuit, out var suitBat), Is.True);
            sSuitBattery = suitBat!.Value.Owner;
        });

        await RunTicks(10);

        var cSuit = ToClient(sSuit);
        EntityUid cInterfaceAction = default;

        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.TryGetComponent<SisNinjaModulesComponent>(sSuit, out var modComp), Is.True);
            Assert.That(modComp!.InstalledCount(), Is.EqualTo(0));

            // Base cloak, throwing star & EMP actions must be locked until chosen in Tiers I-III
            Assert.That(toggleSys.TryActivate(sSuit, user: SPlayer), Is.False,
                "Phase cloak must stay locked until Invisibility is selected in Tier II.");

            var suitComp = SEntMan.GetComponent<NinjaSuitComponent>(sSuit);
            Assert.That(suitComp.EmpActionEntity, Is.Not.Null);
            var empActComp = SEntMan.GetComponent<ActionComponent>(suitComp.EmpActionEntity!.Value);
            Assert.That(empActComp.AttachedEntity, Is.Null,
                "EMP action must not be granted before EmpBurst is installed in Tier III.");
        });

        await Client.WaitAssertion(() =>
        {
            Assert.That(CEntMan.TryGetComponent<NinjaSuitComponent>(cSuit, out var suitComp), Is.True);
            Assert.That(suitComp!.InterfaceActionEntity, Is.Not.Null);
            Assert.That(suitComp.RecallKatanaActionEntity, Is.Not.Null);

            cInterfaceAction = suitComp.InterfaceActionEntity!.Value;
            Assert.That(CEntMan.TryGetComponent<ActionComponent>(cInterfaceAction, out var actComp), Is.True);
            Assert.That(actComp!.AttachedEntity, Is.EqualTo(CPlayer));
        });

        // Open NinjaSuitWindow via OpenNinjaSuitUiEvent
        await Client.WaitPost(() =>
        {
            var actions = CEntMan.System<ActionsSystem>();
            var actComp = CEntMan.GetComponent<ActionComponent>(cInterfaceAction);
            actions.TriggerAction((cInterfaceAction, actComp));
        });

        await RunTicks(4);

        NinjaSuitWindow window = default!;
        NinjaBootOverlay bootOverlay = default!;
        NinjaNeuralMatrixView matrixView = default!;
        NinjaTelemetryView telemetryView = default!;
        NinjaCodexView codexView = default!;
        Label workspaceTitle = default!;
        Label stanceStatusLabel = default!;
        ContainerButton codexTabButton = default!;
        ContainerButton telemetryTabButton = default!;
        ContainerButton matrixTabButton = default!;
        Label chargePercent = default!;
        Label glovesValueLabel = default!;
        NinjaSkillTree skillTree = default!;
        Label inspectorTitle = default!;
        ContainerButton installButton = default!;
        ContainerButton autoDustCritBtn = default!;
        BoxContainer protocolList = default!;
        Label simCodeBadge = default!;
        Label dossierTitle = default!;
        Label cloakValueLabel = default!;
        Label visibilityValueLabel = default!;
        Label energyValueLabel = default!;
        ContainerButton empActionButton = default!;
        ContainerButton recallActionButton = default!;

        await Client.WaitAssertion(() =>
        {
            Assert.That(TryFindWindow<NinjaSuitWindow>(out var found), Is.True);
            window = found!;
            Assert.That(window.IsOpen, Is.True);

            bootOverlay = GetControlFromField<NinjaBootOverlay>("BootOverlay", window);
            matrixView = GetControlFromField<NinjaNeuralMatrixView>("MatrixView", window);
            telemetryView = GetControlFromField<NinjaTelemetryView>("TelemetryView", window);
            codexView = GetControlFromField<NinjaCodexView>("CodexView", window);
            workspaceTitle = GetControlFromField<Label>("WorkspaceTitle", window);
            stanceStatusLabel = GetControlFromField<Label>("StanceStatusLabel", window);
            matrixTabButton = GetControlFromField<ContainerButton>("MatrixTabButton", window);
            codexTabButton = GetControlFromField<ContainerButton>("CodexTabButton", window);
            telemetryTabButton = GetControlFromField<ContainerButton>("TelemetryTabButton", window);
            chargePercent = GetControlFromField<Label>("ChargePercent", window);

            skillTree = GetControlFromField<NinjaSkillTree>("SkillTree", matrixView);
            inspectorTitle = GetControlFromField<Label>("InspectorTitle", matrixView);
            installButton = GetControlFromField<ContainerButton>("InstallModuleButton", matrixView);

            protocolList = GetControlFromField<BoxContainer>("ProtocolList", codexView);
            simCodeBadge = GetControlFromField<Label>("SimCodeBadge", codexView);
            dossierTitle = GetControlFromField<Label>("DossierTitle", codexView);

            glovesValueLabel = GetControlFromField<Label>("GlovesValueLabel", telemetryView);
            cloakValueLabel = GetControlFromField<Label>("CloakValueLabel", telemetryView);
            visibilityValueLabel = GetControlFromField<Label>("VisibilityValueLabel", telemetryView);
            energyValueLabel = GetControlFromField<Label>("EnergyValueLabel", telemetryView);
            empActionButton = GetControlFromField<ContainerButton>("EmpActionButton", telemetryView);
            recallActionButton = GetControlFromField<ContainerButton>("RecallActionButton", telemetryView);
            autoDustCritBtn = GetControlFromField<ContainerButton>("AutoDustCritBtn", telemetryView);

            Assert.That(bootOverlay.IsRunning, Is.True);
            Assert.That(bootOverlay.Visible, Is.True);
        });

        // Click-to-skip BootOverlay
        await ClickControl(bootOverlay);
        await RunTicks(2);

        Vector2 hubCenter = default;
        Vector2 smokeNodePos = default;
        Vector2 johyoNodePos = default;
        Vector2 invisNodePos = default;
        Vector2 empNodePos = default;

        await Client.WaitAssertion(() =>
        {
            Assert.That(bootOverlay.IsRunning, Is.False);
            Assert.That(bootOverlay.Visible, Is.False);

            // 2. Module [01] Fan 5-Arc Web headless geometry (all 15 nodes + hub)
            Assert.That(matrixView.Visible, Is.True);
            Assert.That(workspaceTitle.Text, Is.EqualTo(Loc.GetString("ninja-ui-tab-matrix")));

            hubCenter = skillTree.GetHubCenter();
            Assert.That(hubCenter.LengthSquared(), Is.GreaterThan(0f));

            for (var i = 0; i < NinjaSkillTree.TotalNodes; i++)
            {
                var nPos = skillTree.GetNodePosition(i);
                Assert.That(nPos.LengthSquared(), Is.GreaterThan(0f), $"Node {i} position must resolve headlessly without Draw().");
            }

            smokeNodePos = skillTree.GetNodePosition(0); // Tier 0 Ghost
            johyoNodePos = skillTree.GetNodePosition(1); // Tier 0 Serpent
            invisNodePos = skillTree.GetNodePosition(3); // Tier 1 Ghost (Invisibility)
            empNodePos = skillTree.GetNodePosition(8);   // Tier 2 Steel (EMP Burst)
        });

        // Click hub: Ghost -> Serpent -> Steel
        await ClickAtRelativePixel(skillTree, hubCenter);
        await RunTicks(2);
        await Client.WaitAssertion(() =>
        {
            Assert.That(matrixView.CurrentStance, Is.EqualTo(NinjaStance.Serpent));
            Assert.That(stanceStatusLabel.Text, Does.Contain(Loc.GetString("ninja-ui-stance-serpent")));
        });

        // Click SmokeScreen node, 2-step permanent confirm install
        await ClickAtRelativePixel(skillTree, smokeNodePos);
        await RunTicks(2);
        await Client.WaitAssertion(() =>
        {
            Assert.That(matrixView.CurrentStance, Is.EqualTo(NinjaStance.Ghost));
            Assert.That(inspectorTitle.Text, Is.EqualTo(Loc.GetString("ninja-ui-mod-1-title")));
            Assert.That(installButton.Disabled, Is.False);
        });

        await ClickControl(installButton); // Step 1: confirm prompt
        await RunTicks(1);
        await ClickControl(installButton); // Step 2: send SisSelectNinjaModuleEvent
        await RunTicks(5);

        await Server.WaitAssertion(() =>
        {
            var modComp = SEntMan.GetComponent<SisNinjaModulesComponent>(sSuit);
            Assert.That(modComp.Tier0, Is.EqualTo(SisNinjaModuleId.SmokeScreen));
            Assert.That(modComp.SmokeActionEntity, Is.Not.Null);
            var smokeActComp = SEntMan.GetComponent<ActionComponent>(modComp.SmokeActionEntity!.Value);
            Assert.That(smokeActComp.AttachedEntity, Is.EqualTo(SPlayer));
        });

        // Verify permanent 1-per-tier lockout: Tier 0 Serpent (Johyo) is now permanently locked
        await ClickAtRelativePixel(skillTree, johyoNodePos);
        await RunTicks(2);
        await Client.WaitAssertion(() => Assert.That(installButton.Disabled, Is.True));

        // Attempt forged network select of Johyo on Tier 0 -> server must reject it
        await Client.WaitPost(() =>
            CEntMan.EntityNetManager.SendSystemNetworkMessage(
                new SisSelectNinjaModuleEvent(CEntMan.GetNetEntity(cSuit), SisNinjaModuleId.Johyo)));
        await RunTicks(4);
        await Server.WaitAssertion(() =>
        {
            var modComp = SEntMan.GetComponent<SisNinjaModulesComponent>(sSuit);
            Assert.That(modComp.Tier0, Is.EqualTo(SisNinjaModuleId.SmokeScreen));
        });

        // Install Invisibility (Tier 1 Ghost) and EmpBurst (Tier 2 Steel) via UI
        await ClickAtRelativePixel(skillTree, invisNodePos);
        await RunTicks(1);
        await ClickControl(installButton);
        await RunTicks(1);
        await ClickControl(installButton);
        await RunTicks(4);

        await ClickAtRelativePixel(skillTree, empNodePos);
        await RunTicks(1);
        await ClickControl(installButton);
        await RunTicks(1);
        await ClickControl(installButton);
        await RunTicks(5);

        await Server.WaitAssertion(() =>
        {
            var modComp = SEntMan.GetComponent<SisNinjaModulesComponent>(sSuit);
            Assert.That(modComp.Tier1, Is.EqualTo(SisNinjaModuleId.Invisibility));
            Assert.That(modComp.Tier2, Is.EqualTo(SisNinjaModuleId.EmpBurst));

            var suitComp = SEntMan.GetComponent<NinjaSuitComponent>(sSuit);
            var empActComp = SEntMan.GetComponent<ActionComponent>(suitComp.EmpActionEntity!.Value);
            Assert.That(empActComp.AttachedEntity, Is.EqualTo(SPlayer),
                "Installing EmpBurst must dynamically grant ActionNinjaEmp to the wearer.");
        });

        // 3. Module [03] Tab switching & all 6 protocols in NinjaCodexView (PRT-01 .. PRT-06)
        await ClickControl(codexTabButton);
        await RunTicks(3);
        List<ContainerButton> protocolButtons = default!;
        await Client.WaitAssertion(() =>
        {
            Assert.That(codexView.Visible, Is.True);
            Assert.That(matrixView.Visible, Is.False);
            Assert.That(telemetryView.Visible, Is.False);
            Assert.That(workspaceTitle.Text, Is.EqualTo(Loc.GetString("ninja-ui-tab-codex")));

            protocolButtons = protocolList.Children.OfType<ContainerButton>().ToList();
            Assert.That(protocolButtons.Count, Is.EqualTo(6));
        });

        for (var i = 0; i < 6; i++)
        {
            await ClickControl(protocolButtons[i]);
            await RunTicks(1);
            var idx = i;
            await Client.WaitAssertion(() =>
            {
                Assert.That(codexView.SelectedProtocol, Is.EqualTo(idx));
                Assert.That(simCodeBadge.Text, Is.EqualTo($"PRT-0{idx + 1}"));
                Assert.That(dossierTitle.Text, Does.StartWith($"PRT-0{idx + 1} //"));
                Assert.That(protocolButtons[idx].StyleClasses, Does.Contain("active"));
            });
        }

        // 4. Module [02] Real-time ECS telemetry, Auto-dust toggle & Cloak / EMP / Recall triggers
        await ClickControl(telemetryTabButton);
        await RunTicks(3);
        await Client.WaitAssertion(() =>
        {
            Assert.That(telemetryView.Visible, Is.True);
            Assert.That(workspaceTitle.Text, Is.EqualTo(Loc.GetString("ninja-ui-tab-telemetry")));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(chargePercent.Text, Is.EqualTo("100%"));
                Assert.That(glovesValueLabel.Text, Is.EqualTo(Loc.GetString("ninja-ui-link-gloves-off")));
                Assert.That(cloakValueLabel.Text, Is.EqualTo(Loc.GetString("ninja-ui-tel-cloak-off")));
                Assert.That(empActionButton.Disabled, Is.False);
            }
        });

        // Toggle Auto-dust to OnCrit via UI
        await ClickControl(autoDustCritBtn);
        await RunTicks(4);
        await Server.WaitAssertion(() =>
        {
            var modComp = SEntMan.GetComponent<SisNinjaModulesComponent>(sSuit);
            Assert.That(modComp.AutoDustMode, Is.EqualTo(SisNinjaAutoDustMode.OnCrit));
        });

        // Activate gloves + unlocked cloak + set charge to 150 J (cloak draws 3.6 W + Auto-Smoke draws 12 J)
        await Server.WaitPost(() =>
        {
            Assert.That(toggleSys.TryActivate(sGloves, user: SPlayer), Is.True);
            var batComp = SEntMan.GetComponent<BatteryComponent>(sSuitBattery);
            batterySys.SetCharge((sSuitBattery, batComp), 150f);
            Assert.That(toggleSys.TryActivate(sSuit, user: SPlayer), Is.True);
        });
        await RunTicks(10);

        float drainedCharge = 0f;
        await Server.WaitAssertion(() =>
        {
            var batComp = SEntMan.GetComponent<BatteryComponent>(sSuitBattery);
            drainedCharge = batterySys.GetCharge((sSuitBattery, batComp));
            Assert.That(drainedCharge, Is.LessThan(140f),
                "Cloak + Auto-Smoke should drain power from suit battery.");
        });

        var expectedPct = (int) MathF.Round(drainedCharge / 360f * 100f);
        var expectedCur = (int) MathF.Round(drainedCharge);

        await Client.WaitAssertion(() =>
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(glovesValueLabel.Text, Is.EqualTo(Loc.GetString("ninja-ui-link-gloves-link")));
                Assert.That(cloakValueLabel.Text, Is.EqualTo(Loc.GetString("ninja-ui-tel-cloak-on")));
                Assert.That(CEntMan.HasComponent<StealthComponent>(CPlayer), Is.True);
                Assert.That(visibilityValueLabel.Text, Is.Not.EqualTo("100%"));
                Assert.That(chargePercent.Text, Is.EqualTo($"{expectedPct}%"));
                Assert.That(energyValueLabel.Text,
                    Is.EqualTo(Loc.GetString("ninja-ui-tel-energy-val", ("pct", expectedPct), ("cur", expectedCur), ("max", 360))));
                Assert.That(empActionButton.Disabled, Is.True);
            }
        });

        // Threshold checks: 20% Amber, 50% Amber, 19% Crimson
        var amberColor = Color.FromHex("#FBBF24");
        var crimsonColor = Color.FromHex("#F87171");
        var emeraldColor = Color.FromHex("#4ADE80");

        await Server.WaitPost(() =>
        {
            Assert.That(toggleSys.TryDeactivate(sSuit, user: SPlayer), Is.True);
            var batComp = SEntMan.GetComponent<BatteryComponent>(sSuitBattery);
            batterySys.SetCharge((sSuitBattery, batComp), 360f * 0.196f);
        });
        await RunTicks(5);
        await Client.WaitAssertion(() =>
        {
            Assert.That(chargePercent.Text, Is.EqualTo("20%"));
            Assert.That(chargePercent.ModulateSelfOverride, Is.EqualTo(amberColor));
        });

        await Server.WaitPost(() =>
        {
            var batComp = SEntMan.GetComponent<BatteryComponent>(sSuitBattery);
            batterySys.SetCharge((sSuitBattery, batComp), 360f * 0.504f);
        });
        await RunTicks(5);
        await Client.WaitAssertion(() =>
        {
            Assert.That(chargePercent.Text, Is.EqualTo("50%"));
            Assert.That(chargePercent.ModulateSelfOverride, Is.EqualTo(amberColor));
        });

        await Server.WaitPost(() =>
        {
            var batComp = SEntMan.GetComponent<BatteryComponent>(sSuitBattery);
            batterySys.SetCharge((sSuitBattery, batComp), 360f * 0.194f);
        });
        await RunTicks(5);
        await Client.WaitAssertion(() =>
        {
            Assert.That(chargePercent.Text, Is.EqualTo("19%"));
            Assert.That(chargePercent.ModulateSelfOverride, Is.EqualTo(crimsonColor));
        });

        // Restore full 360 J charge & verify 980x620 layout + action buttons
        await Server.WaitPost(() =>
        {
            var batComp = SEntMan.GetComponent<BatteryComponent>(sSuitBattery);
            batterySys.SetCharge((sSuitBattery, batComp), 360f);
        });
        await Client.WaitPost(() => window.SetSize = new Vector2(980, 620));
        await RunTicks(5);

        await Client.WaitAssertion(() =>
        {
            Assert.That(chargePercent.Text, Is.EqualTo("100%"));
            Assert.That(chargePercent.ModulateSelfOverride, Is.EqualTo(emeraldColor));
            Assert.That(empActionButton.Disabled, Is.False);
            Assert.That(
                MathF.Abs(recallActionButton.Size.X - empActionButton.Size.X),
                Is.LessThanOrEqualTo(1.5f),
                "RecallActionButton and EmpActionButton must maintain 50/50 symmetry at 980x620.");
        });

        // Switch quickly back to Matrix tab just to verify switching works cleanly without wipe errors
        await ClickControl(matrixTabButton);
        await RunTicks(2);
        await ClickControl(telemetryTabButton);
        await RunTicks(2);

        // 5. Trigger Recall & EMP via UI buttons
        EntityUid sTargetCell = default;
        await Server.WaitPost(() =>
        {
            Assert.That(invSys.TryUnequip(SPlayer, "belt", out _, force: true), Is.True);
            var tCoords = SEntMan.GetCoordinates(TargetCoords);
            xformSys.SetCoordinates(sKatana, tCoords);
            sTargetCell = SEntMan.SpawnEntity(BatteryProto, tCoords);
        });
        await RunTicks(5);

        await ClickControl(recallActionButton);
        await RunTicks(10);

        await Server.WaitAssertion(() =>
        {
            Assert.That(HandSys.EnumerateHeld(SPlayer).Contains(sKatana), Is.True,
                "RecallActionButton must recall the bound katana into the player's hand.");
            var batComp = SEntMan.GetComponent<BatteryComponent>(sSuitBattery);
            Assert.That(batterySys.GetCharge((sSuitBattery, batComp)), Is.LessThan(360f));
        });

        await Server.WaitPost(() =>
        {
            var batComp = SEntMan.GetComponent<BatteryComponent>(sSuitBattery);
            batterySys.SetCharge((sSuitBattery, batComp), 360f);
        });
        await RunTicks(5);
        await Client.WaitAssertion(() => Assert.That(empActionButton.Disabled, Is.False));

        await ClickControl(empActionButton);
        await RunTicks(10);

        await Server.WaitAssertion(() =>
        {
            var suitBatComp = SEntMan.GetComponent<BatteryComponent>(sSuitBattery);
            Assert.That(batterySys.GetCharge((sSuitBattery, suitBatComp)), Is.EqualTo(60f).Within(0.5f));

            var targetBatComp = SEntMan.GetComponent<BatteryComponent>(sTargetCell);
            Assert.That(batterySys.GetCharge((sTargetCell, targetBatComp)), Is.LessThan(360f),
                "EMP triggered from EmpActionButton must drain nearby target power cells.");
        });

        // 6. Lifecycle cleanup: close on unequip & entity deletion
        await Server.WaitPost(() =>
        {
            Assert.That(invSys.TryUnequip(SPlayer, "outerClothing", force: true), Is.True);
        });
        await RunTicks(5);
        await Client.WaitAssertion(() =>
        {
            Assert.That(window.IsOpen, Is.False);
            Assert.That(TryFindWindow<NinjaSuitWindow>(out _), Is.False);
        });

        await Server.WaitPost(() =>
        {
            Assert.That(invSys.TryEquip(SPlayer, sSuit, "outerClothing", force: true), Is.True);
        });
        await RunSeconds(1);

        await Client.WaitPost(() =>
        {
            var ev = new OpenNinjaSuitUiEvent { Performer = CPlayer };
            CEntMan.EventBus.RaiseLocalEvent(cSuit, ev);
        });
        await RunTicks(4);

        NinjaSuitWindow reopened = default!;
        await Client.WaitAssertion(() =>
        {
            Assert.That(TryFindWindow<NinjaSuitWindow>(out var found), Is.True);
            reopened = found!;
            Assert.That(reopened.IsOpen, Is.True);
        });

        await Server.WaitPost(() => SEntMan.DeleteEntity(sSuit));
        await RunTicks(5);
        await Client.WaitAssertion(() =>
        {
            Assert.That(reopened.IsOpen, Is.False);
            Assert.That(TryFindWindow<NinjaSuitWindow>(out _), Is.False);
        });
    }

    private async Task ClickAtRelativePixel(Control control, Vector2 relativePixelPos, BoundKeyFunction? function = null)
    {
        function ??= EngineKeyFunctions.UIClick;
        var screenCoords = new ScreenCoordinates(
            control.GlobalPixelPosition + relativePixelPos,
            control.Window?.Id ?? default);

        var relativePos = screenCoords.Position / control.UIScale - control.GlobalPosition;

        var downArgs = new GUIBoundKeyEventArgs(
            function.Value,
            BoundKeyState.Down,
            screenCoords,
            default,
            relativePos,
            relativePixelPos);

        await Client.DoGuiEvent(control, downArgs);
        await RunTicks(1);

        var upArgs = new GUIBoundKeyEventArgs(
            function.Value,
            BoundKeyState.Up,
            screenCoords,
            default,
            relativePos,
            relativePixelPos);

        await Client.DoGuiEvent(control, upArgs);
        await RunTicks(1);
    }
}
