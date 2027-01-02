using System.Globalization;
using BorealIceworks.Core.Events;
using BorealIceworks.Core.Simulation;

namespace BorealIceworks.Core.Sensors;

/// <summary>
/// Edge-triggered sensor observer that logs alarm activation and clearance entries (D4, D25).
/// </summary>
public sealed class AlarmSystem : EdgeTriggeredSensorObserver
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AlarmSystem"/> class.
    /// </summary>
    /// <param name="eventLog">The shared simulation event log.</param>
    /// <param name="clock">The simulation clock providing event timestamps.</param>
    public AlarmSystem(ISimulationEventLog eventLog, ISimulationClock clock)
        : base(eventLog, clock)
    {
    }

    /// <inheritdoc />
    protected override SimulationEvent CreateEnteredEvent(Sensor sensor, double simTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(sensor);

        string message = string.Create(
            CultureInfo.InvariantCulture,
            $"Alarm entered: {sensor.Name} (Id={sensor.Id}) reading {sensor.MeasuredValue} >= threshold {sensor.AlarmThreshold}.");

        return new SimulationEvent(simTimeSeconds, EventCategory.Alarm, EventSeverity.Warning, message);
    }

    /// <inheritdoc />
    protected override SimulationEvent CreateClearedEvent(Sensor sensor, double simTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(sensor);

        string message = string.Create(
            CultureInfo.InvariantCulture,
            $"Alarm cleared: {sensor.Name} (Id={sensor.Id}) reading {sensor.MeasuredValue} < threshold {sensor.AlarmThreshold}.");

        return new SimulationEvent(simTimeSeconds, EventCategory.Alarm, EventSeverity.Info, message);
    }
}