// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Robust.Shared.Serialization;

namespace Content.SIS.Shared.Ninja.Events;

/// <summary>
/// Client -> server request to permanently install one module into its tier slot.
/// </summary>
[Serializable, NetSerializable]
public sealed class SisSelectNinjaModuleEvent(NetEntity suit, SisNinjaModuleId module) : EntityEventArgs
{
    public readonly NetEntity Suit = suit;
    public readonly SisNinjaModuleId Module = module;
}

/// <summary>
/// Client -> server request to switch the common Auto-dust contingency trigger.
/// </summary>
[Serializable, NetSerializable]
public sealed class SisSetAutoDustModeEvent(NetEntity suit, SisNinjaAutoDustMode mode) : EntityEventArgs
{
    public readonly NetEntity Suit = suit;
    public readonly SisNinjaAutoDustMode Mode = mode;
}

/// <summary>
/// Client -> server request to toggle Smoke Screen automatic trigger mode.
/// </summary>
[Serializable, NetSerializable]
public sealed class SisSetAutoSmokeEvent(NetEntity suit, bool enabled) : EntityEventArgs
{
    public readonly NetEntity Suit = suit;
    public readonly bool Enabled = enabled;
}

/// <summary>Tier I Ghost action event: deploys dense smoke cloud around wearer.</summary>
public sealed partial class SisSmokeScreenActionEvent : InstantActionEvent;

/// <summary>Tier I Serpent action event: launches chained kunai (Jōhyō) to yank target.</summary>
public sealed partial class SisJohyoActionEvent : WorldTargetActionEvent;

/// <summary>Tier II Serpent action event: injects SisChiyurizine healing cocktail into bloodstream.</summary>
public sealed partial class SisHealingCocktailActionEvent : InstantActionEvent;

/// <summary>Tier II Steel action event: injects SisNinjaAdrenaline combat stimulant.</summary>
public sealed partial class SisAdrenalineBoostActionEvent : InstantActionEvent;
