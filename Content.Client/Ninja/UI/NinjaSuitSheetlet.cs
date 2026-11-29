using Content.Client.Ninja.UI.Controls;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Client.Stylesheets.SheetletConfigs;
using Content.Client.Stylesheets.Sheetlets;
using Content.Client.Stylesheets.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Maths;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Ninja.UI;

/// <summary>
/// STOLAS // SPIDER OS design system stylesheet:
/// 2 semantic accent poles (Structural Amber #E89B2D + active path Emerald/Cyan/Gold, Critical Crimson #F87171),
/// strictly 3 font sizes (15pt headings, 12pt body/controls, 10pt metadata), consistent 4/8 spacing grid,
/// and crisp bordered interactive buttons (no muddy black-on-black texture modulation).
/// </summary>
[CommonSheetlet]
public sealed class NinjaSuitSheetlet<T> : Sheetlet<T> where T : PalettedStylesheet, IButtonConfig
{
    private static readonly string[] MonoRegularPaths =
    [
        "/Fonts/_Goobstation/NotoSansMono/NotoSansMono-Regular.ttf",
        "/Fonts/NotoSans/NotoSans-Regular.ttf",
        "/Fonts/NotoSans/NotoSansSymbols-Regular.ttf",
        "/Fonts/NotoSans/NotoSansSymbols2-Regular.ttf",
    ];

    private static readonly string[] MonoBoldPaths =
    [
        "/Fonts/_Goobstation/NotoSansMono/NotoSansMono-Bold.ttf",
        "/Fonts/NotoSans/NotoSans-Bold.ttf",
        "/Fonts/NotoSans/NotoSansSymbols-Bold.ttf",
        "/Fonts/NotoSans/NotoSansSymbols2-Regular.ttf",
    ];

    // Neutral dark hardware surfaces & 1px structural borders
    private static readonly Color ChassisBg = Color.FromHex("#242E2A");
    private static readonly Color RailBg = Color.FromHex("#0F1513");
    private static readonly Color WorkspaceBg = Color.FromHex("#090E0C");
    private static readonly Color PanelBorder = Color.FromHex("#23332C");

    // Recessed CRT display wells
    private static readonly Color CrtSolidBg = Color.FromHex("#040907");
    private static readonly Color CrtTranslucentBg = Color.FromHex("#040907").WithAlpha(0.78f);
    private static readonly Color CrtBorder = Color.FromHex("#1D332B");

    // Interactive button fills & borders (always high-contrast against #040907 / #0F1513)
    private static readonly Color BtnFill = Color.FromHex("#141F1B");
    private static readonly Color BtnBorder = Color.FromHex("#2D463C");
    private static readonly Color BtnHoverFill = Color.FromHex("#1B2B25");
    private static readonly Color BtnHoverBorder = Color.FromHex("#4ADE80");
    private static readonly Color BtnPressedFill = Color.FromHex("#0D1714");
    private static readonly Color BtnActiveFill = Color.FromHex("#113024");
    private static readonly Color BtnActiveHoverFill = Color.FromHex("#163D2E");
    private static readonly Color BtnDisabledFill = Color.FromHex("#0A100E");
    private static readonly Color BtnDisabledBorder = Color.FromHex("#19231F");

    private static readonly Color ActionRecallFill = Color.FromHex("#0E262E");
    private static readonly Color ActionRecallHoverFill = Color.FromHex("#143540");
    private static readonly Color ActionRecallBorder = Color.FromHex("#22D3EE");

    private static readonly Color ActionEmpFill = Color.FromHex("#2B1F0E");
    private static readonly Color ActionEmpHoverFill = Color.FromHex("#3B2B14");
    private static readonly Color ActionEmpBorder = Color.FromHex("#FBBF24");

    private static readonly Color InstallFill = Color.FromHex("#143326");
    private static readonly Color InstallHoverFill = Color.FromHex("#1B4735");
    private static readonly Color InstallBorder = Color.FromHex("#4ADE80");

    // Design System semantic poles
    private static readonly Color RibbonOrange = Color.FromHex("#E05A1A");
    private static readonly Color RibbonAmber = Color.FromHex("#ECA426");
    private static readonly Color RibbonGreen = Color.FromHex("#4ADE80");

    private static readonly Color VotvAmber = Color.FromHex("#E89B2D");
    private static readonly Color Accent = Color.FromHex("#4ADE80");

    private static readonly Color Text = Color.FromHex("#D8F3E5");
    private static readonly Color TextDim = Color.FromHex("#79A38F");
    private static readonly Color NoteDim = Color.FromHex("#537867");
    private static readonly Color ChipBg = Color.FromHex("#091410");
    private static readonly Color ChipBorder = Color.FromHex("#22382F");

    private static readonly Color BootBg = Color.FromHex("#020705");
    private static readonly Color BootLogBg = Color.FromHex("#010503");
    private static readonly Color BootLineText = Color.FromHex("#7DE8A8");

    private static StyleBoxFlat FlatBox(
        Color background,
        Color border,
        float padH = 8f,
        float padV = 6f,
        float borderThick = 1f)
    {
        var box = new StyleBoxFlat(background)
        {
            BorderColor = border,
            BorderThickness = new Thickness(borderThick),
        };
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, padH);
        box.SetContentMarginOverride(StyleBox.Margin.Vertical, padV);
        return box;
    }

    private static StyleBoxTexture ChamferBox(StyleBoxTexture src, float padH, float padV)
    {
        var box = new StyleBoxTexture(src);
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, padH);
        box.SetContentMarginOverride(StyleBox.Margin.Vertical, padV);
        return box;
    }

    private Font MonoFont(int size, bool bold = false)
    {
        return ResCache.GetFont(bold ? MonoBoldPaths : MonoRegularPaths, size);
    }

    public override StyleRule[] GetRules(T sheet, object config)
    {
        var bodyFont = sheet.BaseFont;
        var baseTex = StyleBoxHelpers.BaseStyleBox(sheet);

        // Strictly 3 font sizes across the entire terminal: 15 / 12 / 10
        var mono10 = MonoFont(10);
        var mono10Bold = MonoFont(10, bold: true);
        var mono12 = MonoFont(12);
        var mono12Bold = MonoFont(12, bold: true);
        var mono15Bold = MonoFont(15, bold: true);

        return
        [
            // ---------------------------------------------------------- Outer SS14 chassis & rail
            E<PanelContainer>()
                .Class("NinjaUiChassis")
                .Prop(PanelContainer.StylePropertyPanel, ChamferBox(baseTex, 6f, 6f))
                .Modulate(ChassisBg),

            E<NinjaBackdrop>()
                .Class("NinjaUiRoot"),

            E<PanelContainer>()
                .Class("NinjaUiRail")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(RailBg, PanelBorder, 10f, 10f)),

            E<PanelContainer>()
                .Class("NinjaUiWorkspace")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(WorkspaceBg, PanelBorder, 6f, 6f)),

            E<PanelContainer>()
                .Class("NinjaUiTelemetryBox")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(CrtSolidBg, CrtBorder, 10f, 8f)),

            // VotV 3-Stripe Retro Ribbon
            E<PanelContainer>()
                .Class("NinjaUiRibbonA")
                .Prop(PanelContainer.StylePropertyPanel, new StyleBoxFlat(RibbonOrange)),

            E<PanelContainer>()
                .Class("NinjaUiRibbonB")
                .Prop(PanelContainer.StylePropertyPanel, new StyleBoxFlat(RibbonAmber)),

            E<PanelContainer>()
                .Class("NinjaUiRibbonC")
                .Prop(PanelContainer.StylePropertyPanel, new StyleBoxFlat(RibbonGreen)),

            // ---------------------------------------------------------- Clean 1px bordered panels
            E<PanelContainer>()
                .Class("NinjaUiScopeBezel")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(CrtTranslucentBg, CrtBorder, 4f, 4f, 1.5f)),

            E<PanelContainer>()
                .Class("NinjaUiCrtReadout")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(CrtTranslucentBg, CrtBorder, 12f, 8f)),

            E<PanelContainer>()
                .Class("NinjaUiInspectorPanel")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(CrtTranslucentBg, CrtBorder, 12f, 8f)),

            E<PanelContainer>()
                .Class("NinjaUiStatChip")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(ChipBg, ChipBorder, 8f, 3f)),

            E<PanelContainer>()
                .Class("NinjaUiSchematicWell")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(CrtTranslucentBg, CrtBorder, 8f, 8f)),

            E<PanelContainer>()
                .Class("NinjaUiGraphWell")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(CrtTranslucentBg, CrtBorder, 8f, 6f)),

            E<PanelContainer>()
                .Class("NinjaUiCodexListPanel")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(RailBg.WithAlpha(0.92f), PanelBorder, 8f, 8f)),

            E<PanelContainer>()
                .Class("NinjaUiCodexVisualizerWell")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(CrtTranslucentBg, CrtBorder, 8f, 8f)),

            E<PanelContainer>()
                .Class("NinjaUiCodexDossierWell")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(CrtTranslucentBg, CrtBorder, 12f, 10f)),

            // ---------------------------------------------------------- Rail navigation buttons (height 34)
            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .MinHeight(34f),

            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .PseudoNormal()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnFill, BtnBorder, 8f, 5f)),

            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .PseudoHovered()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnHoverFill, BtnHoverBorder, 8f, 5f)),

            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .PseudoPressed()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnPressedFill, BtnHoverBorder, 8f, 5f)),

            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .Class("active")
                .PseudoNormal()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnActiveFill, Accent, 8f, 5f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .Class("active")
                .PseudoHovered()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnActiveHoverFill, Accent, 8f, 5f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .ParentOf(E<BoxContainer>())
                .ParentOf(E<Label>())
                .Font(mono12Bold)
                .FontColor(TextDim),

            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .PseudoHovered()
                .ParentOf(E<BoxContainer>())
                .ParentOf(E<Label>())
                .FontColor(Text),

            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .Class("active")
                .ParentOf(E<BoxContainer>())
                .ParentOf(E<Label>())
                .FontColor(Accent),

            E<PanelContainer>()
                .Class("NinjaUiRailLed")
                .Prop(PanelContainer.StylePropertyPanel, new StyleBoxFlat(NoteDim)),

            E<ContainerButton>()
                .Class("NinjaUiRailNavBtn")
                .Class("active")
                .ParentOf(E<BoxContainer>())
                .ParentOf(E<PanelContainer>().Class("NinjaUiRailLed"))
                .Prop(PanelContainer.StylePropertyPanel, new StyleBoxFlat(Accent)),

            // ---------------------------------------------------------- Segmented / Path / Auto-Dust buttons
            E<ContainerButton>()
                .Class("NinjaUiSegBtn")
                .MinHeight(28f),

            E<ContainerButton>()
                .Class("NinjaUiSegBtn")
                .PseudoNormal()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnFill, BtnBorder, 10f, 4f)),

            E<ContainerButton>()
                .Class("NinjaUiSegBtn")
                .PseudoHovered()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnHoverFill, VotvAmber, 10f, 4f)),

            E<ContainerButton>()
                .Class("NinjaUiSegBtn")
                .PseudoPressed()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnPressedFill, VotvAmber, 10f, 4f)),

            E<ContainerButton>()
                .Class("NinjaUiSegBtn")
                .Class("active")
                .PseudoNormal()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnActiveFill, Accent, 10f, 4f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiSegBtn")
                .Class("active")
                .PseudoHovered()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnActiveHoverFill, Accent, 10f, 4f, 1.5f)),

            E<Label>()
                .Class("NinjaUiSegBtnLabel")
                .Font(mono10Bold)
                .FontColor(TextDim),

            E<ContainerButton>()
                .Class("NinjaUiSegBtn")
                .Class("active")
                .ParentOf(E<Label>().Class("NinjaUiSegBtnLabel"))
                .FontColor(Accent),

            // ---------------------------------------------------------- Module Install Button ([01])
            E<ContainerButton>()
                .Class("NinjaUiInstallBtn")
                .MinHeight(36f),

            E<ContainerButton>()
                .Class("NinjaUiInstallBtn")
                .PseudoNormal()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(InstallFill, InstallBorder, 12f, 6f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiInstallBtn")
                .PseudoHovered()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(InstallHoverFill, Accent, 12f, 6f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiInstallBtn")
                .PseudoPressed()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnPressedFill, Accent, 12f, 6f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiInstallBtn")
                .PseudoDisabled()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnDisabledFill, BtnDisabledBorder, 12f, 6f)),

            E<Label>()
                .Class("NinjaUiInstallBtnLabel")
                .Font(mono12Bold)
                .FontColor(Text),

            E<ContainerButton>()
                .Class("NinjaUiInstallBtn")
                .PseudoDisabled()
                .ParentOf(E<Label>().Class("NinjaUiInstallBtnLabel"))
                .FontColor(NoteDim),

            // ---------------------------------------------------------- Action trigger buttons ([02]) - crisp 1.5px borders!
            E<ContainerButton>()
                .Class("NinjaUiActionBtn")
                .MinHeight(52f),

            E<ContainerButton>()
                .Class("NinjaUiActionBtn")
                .Class("recall")
                .PseudoNormal()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(ActionRecallFill, ActionRecallBorder, 12f, 8f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiActionBtn")
                .Class("recall")
                .PseudoHovered()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(ActionRecallHoverFill, ActionRecallBorder, 12f, 8f, 2f)),

            E<ContainerButton>()
                .Class("NinjaUiActionBtn")
                .Class("emp")
                .PseudoNormal()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(ActionEmpFill, ActionEmpBorder, 12f, 8f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiActionBtn")
                .Class("emp")
                .PseudoHovered()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(ActionEmpHoverFill, ActionEmpBorder, 12f, 8f, 2f)),

            E<ContainerButton>()
                .Class("NinjaUiActionBtn")
                .PseudoPressed()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnPressedFill, Text, 12f, 8f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiActionBtn")
                .PseudoDisabled()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnDisabledFill, BtnDisabledBorder, 12f, 8f)),

            E<Label>()
                .Class("NinjaUiActionBtnTitle")
                .Font(mono12Bold)
                .FontColor(Text),

            E<Label>()
                .Class("NinjaUiActionBtnSub")
                .Font(mono10)
                .FontColor(TextDim),

            // ---------------------------------------------------------- Codex protocol buttons ([03])
            E<ContainerButton>()
                .Class("NinjaUiCodexBtn")
                .MinHeight(42f),

            E<ContainerButton>()
                .Class("NinjaUiCodexBtn")
                .PseudoNormal()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnFill, BtnBorder, 10f, 6f)),

            E<ContainerButton>()
                .Class("NinjaUiCodexBtn")
                .PseudoHovered()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnHoverFill, BtnHoverBorder, 10f, 6f)),

            E<ContainerButton>()
                .Class("NinjaUiCodexBtn")
                .PseudoPressed()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnPressedFill, BtnHoverBorder, 10f, 6f)),

            E<ContainerButton>()
                .Class("NinjaUiCodexBtn")
                .Class("active")
                .PseudoNormal()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnActiveFill, Accent, 10f, 6f, 1.5f)),

            E<ContainerButton>()
                .Class("NinjaUiCodexBtn")
                .Class("active")
                .PseudoHovered()
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnActiveHoverFill, Accent, 10f, 6f, 1.5f)),

            E<Label>()
                .Class("NinjaUiCodexBtnCode")
                .Font(mono10Bold)
                .FontColor(VotvAmber),

            E<Label>()
                .Class("NinjaUiCodexBtnLabel")
                .Font(mono12)
                .FontColor(TextDim),

            E<ContainerButton>()
                .Class("NinjaUiCodexBtn")
                .PseudoHovered()
                .ParentOf(E<BoxContainer>())
                .ParentOf(E<BoxContainer>())
                .ParentOf(E<Label>().Class("NinjaUiCodexBtnLabel"))
                .FontColor(Text),

            E<ContainerButton>()
                .Class("NinjaUiCodexBtn")
                .Class("active")
                .ParentOf(E<BoxContainer>())
                .ParentOf(E<BoxContainer>())
                .ParentOf(E<Label>().Class("NinjaUiCodexBtnLabel"))
                .FontColor(Accent),

            E<PanelContainer>()
                .Class("NinjaUiCodexLed")
                .Prop(PanelContainer.StylePropertyPanel, new StyleBoxFlat(NoteDim)),

            E<ContainerButton>()
                .Class("NinjaUiCodexBtn")
                .Class("active")
                .ParentOf(E<BoxContainer>())
                .ParentOf(E<PanelContainer>().Class("NinjaUiCodexLed"))
                .Prop(PanelContainer.StylePropertyPanel, new StyleBoxFlat(Accent)),

            // ---------------------------------------------------------- Strictly 3 font sizes (15 / 12 / 10)
            E<PanelContainer>()
                .Class("NinjaUiHeaderChip")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(ChipBg, ChipBorder, 6f, 2f)),

            E<Label>()
                .Class("NinjaUiHeaderChipText")
                .Font(mono10Bold)
                .FontColor(TextDim),

            E<Label>()
                .Class("NinjaUiTitle")
                .Font(mono15Bold)
                .FontColor(VotvAmber),

            E<Label>()
                .Class("NinjaUiHeaderTitle")
                .Font(mono12Bold)
                .FontColor(VotvAmber),

            E<Label>()
                .Class("NinjaUiHeaderStatus")
                .Font(mono10Bold)
                .FontColor(Accent),

            E<Label>()
                .Class("NinjaUiDeckHeader")
                .Font(mono10Bold)
                .FontColor(VotvAmber),

            E<Label>()
                .Class("NinjaUiMono")
                .Font(mono12)
                .FontColor(TextDim),

            E<Label>()
                .Class("NinjaUiMonoDim")
                .Font(mono10)
                .FontColor(NoteDim),

            E<Label>()
                .Class("NinjaUiBranchBadge")
                .Font(mono10Bold)
                .FontColor(Accent),

            E<Label>()
                .Class("NinjaUiChargeValue")
                .Font(mono15Bold)
                .FontColor(Accent),

            E<Label>()
                .Class("NinjaUiSectionHeading")
                .Font(mono15Bold)
                .FontColor(Accent),

            E<Label>()
                .Class("NinjaUiNote")
                .Font(mono10)
                .FontColor(NoteDim),

            E<Label>()
                .Class("NinjaUiStatChipText")
                .Font(mono10Bold)
                .FontColor(Text),

            E<Label>()
                .Class("NinjaUiKvKey")
                .Font(mono10Bold)
                .FontColor(TextDim),

            E<Label>()
                .Class("NinjaUiKvVal")
                .Font(mono12Bold)
                .FontColor(Text),

            E<RichTextLabel>()
                .Class("NinjaUiDetailText")
                .Font(bodyFont.GetFont(12)),

            // ---------------------------------------------------------- Canvas & Overlay font hooks
            E<ContainerButton>()
                .Class("NinjaUiSkillTree")
                .Prop(ContainerButton.StylePropertyStyleBox, new StyleBoxFlat(Color.Transparent))
                .Font(mono12),

            E<NinjaHackerFeed>()
                .Class("NinjaUiHackerFeed")
                .Font(mono10),

            E<NinjaSuitSchematic>()
                .Class("NinjaUiSuitSchematic")
                .Font(mono10),

            E<NinjaPowerGraph>()
                .Class("NinjaUiPowerGraph")
                .Font(mono10),

            E<NinjaProtocolVisualizer>()
                .Class("NinjaUiProtocolVisualizer")
                .Font(mono10),

            E<NinjaBootOverlay>()
                .Class("NinjaUiBootOverlay")
                .Font(mono12),

            E<ContainerButton>()
                .Class("NinjaUiTipRow")
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnFill, BtnBorder, 10f, 6f)),

            E<ContainerButton>()
                .Class("NinjaUiTipRow")
                .Class(NinjaTipIcon.PinnedClass)
                .Prop(ContainerButton.StylePropertyStyleBox, FlatBox(BtnActiveFill, Accent, 10f, 6f)),

            E<Label>()
                .Class("NinjaUiBootTitle")
                .Font(mono15Bold)
                .FontColor(Accent),

            E<PanelContainer>()
                .Class("NinjaUiBootLogPanel")
                .Prop(PanelContainer.StylePropertyPanel, FlatBox(BootLogBg, CrtBorder, 12f, 8f, 1.5f))
                .MinHeight(155f),

            E<Label>()
                .Class("NinjaUiBootLine")
                .Font(mono12)
                .FontColor(BootLineText),

            E<PanelContainer>()
                .Class("NinjaUiBootFallbackBg")
                .Prop(PanelContainer.StylePropertyPanel, new StyleBoxFlat(BootBg)),
        ];
    }
}
