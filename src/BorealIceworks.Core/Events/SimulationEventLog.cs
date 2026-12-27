using System.Collections.ObjectModel;

namespace BorealIceworks.Core.Events;

/// <summary>
/// Default in-memory implementation of <see cref="ISimulationEventLog"/> enforcing chronological order (D4).
/// </summary>
public sealed class SimulationEventLog : ISimulationEventLog
{
    private readonly List<SimulationEvent> _events = [];
    private readonly ReadOnlyCollection<SimulationEvent> _readOnlyEvents;

    /// <summary>
    /// Initializes a new empty instance of <see cref="SimulationEventLog"/>.
    /// </summary>
    public SimulationEventLog()
    {
        _readOnlyEvents = _events.AsReadOnly();
    }

    /// <inheritdoc />
    public IReadOnlyList<SimulationEvent> Events => _readOnlyEvents;

    /// <inheritdoc />
    public void Record(SimulationEvent e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (_events.Count > 0 && e.SimTimeSeconds < _events[^1].SimTimeSeconds)
        {
            throw new ArgumentException(
                $"Event simulation time ({e.SimTimeSeconds}) cannot be earlier than the last recorded event time ({_events[^1].SimTimeSeconds}).",
                nameof(e));
        }

        _events.Add(e);
    }
}