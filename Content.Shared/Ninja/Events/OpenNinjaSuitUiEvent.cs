using Content.Shared.Actions;

namespace Content.Shared.Ninja.Events;

/// <summary>
/// Raised by the ninja suit's "interface" action.
/// Purely a UI trigger: it performs no gameplay effect and sends nothing to the server.
/// </summary>
public sealed partial class OpenNinjaSuitUiEvent : InstantActionEvent;
