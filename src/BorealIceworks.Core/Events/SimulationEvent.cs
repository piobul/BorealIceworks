namespace BorealIceworks.Core.Events;

/// <summary>
/// Represents an immutable, timestamped domain event recorded in <see cref="ISimulationEventLog"/> (D4).
/// </summary>
public sealed record SimulationEvent
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SimulationEvent"/> record.
    /// </summary>
    /// <param name="simTimeSeconds">The non-negative, finite simulation timestamp in seconds.</param>
    /// <param name="category">The domain category of the event.</param>
    /// <param name="severity">The severity level of the event.</param>
    /// <param name="message">The non-empty human-readable description of the event.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="simTimeSeconds"/> is negative, <see cref="double.NaN"/>, or infinite,
    /// or when <paramref name="category"/> or <paramref name="severity"/> is not a defined enum value.
    /// </exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="message"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="message"/> is empty or whitespace.</exception>
    public SimulationEvent(
        double simTimeSeconds,
        EventCategory category,
        EventSeverity severity,
        string message)
    {
        if (!double.IsFinite(simTimeSeconds) || simTimeSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(simTimeSeconds),
                simTimeSeconds,
                "Simulation time must be a finite, non-negative number.");
        }

        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(
                nameof(category),
                category,
                "Event category must be a defined EventCategory value.");
        }

        if (!Enum.IsDefined(severity))
        {
            throw new ArgumentOutOfRangeException(
                nameof(severity),
                severity,
                "Event severity must be a defined EventSeverity value.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        SimTimeSeconds = simTimeSeconds;
        Category = category;
        Severity = severity;
        Message = message;
    }

    /// <summary>
    /// Gets the simulation timestamp in seconds when the event occurred.
    /// </summary>
    public double SimTimeSeconds { get; }

    /// <summary>
    /// Gets the domain category of the event.
    /// </summary>
    public EventCategory Category { get; }

    /// <summary>
    /// Gets the severity level of the event.
    /// </summary>
    public EventSeverity Severity { get; }

    /// <summary>
    /// Gets the human-readable event message.
    /// </summary>
    public string Message { get; }
}