namespace BorealIceworks.Core.Events;

/// <summary>
/// Defines the single shared domain event log for recording and reading chronological simulation events (D4).
/// </summary>
public interface ISimulationEventLog
{
    /// <summary>
    /// Gets a read-only view of all recorded events in insertion (chronological) order.
    /// </summary>
    IReadOnlyList<SimulationEvent> Events { get; }

    /// <summary>
    /// Appends a domain event to the log.
    /// </summary>
    /// <param name="e">The event to record.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="e"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="e"/> has a simulation time earlier than the last recorded event.
    /// </exception>
    void Record(SimulationEvent e);
}