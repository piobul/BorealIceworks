namespace BorealIceworks.Core.Events;

/// <summary>
/// Specifies the severity level of a domain event recorded in the simulation event log (D4).
/// </summary>
public enum EventSeverity
{
    /// <summary>
    /// Informational event with no immediate operational hazard.
    /// </summary>
    Info,

    /// <summary>
    /// Caution event indicating an abnormal condition, rejection, or degraded operation.
    /// </summary>
    Warning,

    /// <summary>
    /// Critical event indicating an emergency, SCRAM, or severe safety threshold breach.
    /// </summary>
    Critical
}