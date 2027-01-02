using BorealIceworks.Core.Events;
using BorealIceworks.Core.Simulation;

namespace BorealIceworks.Core.Sensors;

/// <summary>
/// Base observer that detects threshold crossings per sensor instance and records edge-triggered events (D4, D25).
/// </summary>
public abstract class EdgeTriggeredSensorObserver : ISensorObserver
{
    private readonly ISimulationEventLog _eventLog;
    private readonly ISimulationClock _clock;
    private readonly HashSet<Sensor> _activeSensors = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Initializes a new instance of the <see cref="EdgeTriggeredSensorObserver"/> class.
    /// </summary>
    /// <param name="eventLog">The shared simulation event log.</param>
    /// <param name="clock">The simulation clock providing event timestamps.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="eventLog"/> or <paramref name="clock"/> is <see langword="null"/>.
    /// </exception>
    protected EdgeTriggeredSensorObserver(ISimulationEventLog eventLog, ISimulationClock clock)
    {
        ArgumentNullException.ThrowIfNull(eventLog);
        ArgumentNullException.ThrowIfNull(clock);

        _eventLog = eventLog;
        _clock = clock;
    }

    /// <summary>
    /// Evaluates the sensor reading against its alarm threshold and records an event only on enter or clear edges.
    /// </summary>
    /// <param name="sensor">The publisher sensor to inspect.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="sensor"/> is <see langword="null"/>.</exception>
    public void Update(Sensor sensor)
    {
        ArgumentNullException.ThrowIfNull(sensor);

        bool isActive = sensor.MeasuredValue >= sensor.AlarmThreshold;
        bool wasActive = _activeSensors.Contains(sensor);

        if (isActive == wasActive)
        {
            return;
        }

        double simTimeSeconds = _clock.SimTimeSeconds;
        SimulationEvent simulationEvent = isActive
            ? CreateEnteredEvent(sensor, simTimeSeconds)
            : CreateClearedEvent(sensor, simTimeSeconds);

        _eventLog.Record(simulationEvent);

        if (isActive)
        {
            _activeSensors.Add(sensor);
        }
        else
        {
            _activeSensors.Remove(sensor);
        }
    }

    /// <summary>
    /// Creates the domain event logged when the sensor reading reaches or exceeds its alarm threshold.
    /// </summary>
    /// <param name="sensor">The sensor that entered the alarm threshold.</param>
    /// <param name="simTimeSeconds">The simulation timestamp in seconds.</param>
    protected abstract SimulationEvent CreateEnteredEvent(Sensor sensor, double simTimeSeconds);

    /// <summary>
    /// Creates the domain event logged when the sensor reading drops below its alarm threshold.
    /// </summary>
    /// <param name="sensor">The sensor that cleared the alarm threshold.</param>
    /// <param name="simTimeSeconds">The simulation timestamp in seconds.</param>
    protected abstract SimulationEvent CreateClearedEvent(Sensor sensor, double simTimeSeconds);
}