namespace BorealIceworks.Core.Events;

/// <summary>
/// Categorizes domain events recorded in the simulation event log (D4).
/// </summary>
public enum EventCategory
{
    /// <summary>
    /// Threshold-based alarm activation or clearance event.
    /// </summary>
    Alarm,

    /// <summary>
    /// Executed or rejected operator command event.
    /// </summary>
    Command,

    /// <summary>
    /// Ship or reactor emergency lifecycle event.
    /// </summary>
    Emergency,

    /// <summary>
    /// Reactor operating state transition event.
    /// </summary>
    StateChange,

    /// <summary>
    /// Route progress, scanning, or navigation event.
    /// </summary>
    Navigation,

    /// <summary>
    /// Infrastructure, simulation loop, or system-level event.
    /// </summary>
    System
}