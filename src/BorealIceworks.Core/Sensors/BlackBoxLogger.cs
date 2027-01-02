using System.Globalization;
using BorealIceworks.Core.Events;
using BorealIceworks.Core.Simulation;

namespace BorealIceworks.Core.Sensors;

/// <summary>
/// Edge-triggered sensor observer that records threshold crossings as system entries for the black-box log (D4, D25).
/// </summary>
public sealed class BlackBoxLogger : EdgeTriggeredSensorObserver
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlackBoxLogger"/> class.
    /// </summary>
    /// <param name="eventLog">The shared simulation event log.</param>
    /// <param name="clock">The simulation clock providing event timestamps.</param>
    public BlackBoxLogger(ISimulationEventLog eventLog, ISimulationClock clock)
        : base(eventLog, clock)
    {
    }

    /// <inheritdoc />
    protected override SimulationEvent CreateEnteredEvent(Sensor sensor, double simTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(sensor);

        string message = string.Create(
            CultureInfo.InvariantCulture,
            $"Threshold entered: {sensor.Name} (Id={sensor.Id}) reading={sensor.MeasuredValue}, threshold={sensor.AlarmThreshold}.");

        return new SimulationEvent(simTimeSeconds, EventCategory.System, EventSeverity.Info, message);
    }

    /// <inheritdoc />
    protected override SimulationEvent CreateClearedEvent(Sensor sensor, double simTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(sensor);

        string message = string.Create(
            CultureInfo.InvariantCulture,
            $"Threshold cleared: {sensor.Name} (Id={sensor.Id}) reading={sensor.MeasuredValue}, threshold={sensor.AlarmThreshold}.");

        return new SimulationEvent(simTimeSeconds, EventCategory.System, EventSeverity.Info, message);
    }
}