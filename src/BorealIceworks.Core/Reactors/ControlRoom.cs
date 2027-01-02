using System.Collections.ObjectModel;
using BorealIceworks.Core.Sensors;

namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Coordinates sensor measurement/notification and issues edge-latched deferred state requests to <see cref="Reactor"/> (D20, D25).
/// </summary>
public sealed class ControlRoom
{
    private readonly Reactor _reactor;
    private readonly TemperatureSensor _coreSensor;
    private readonly TemperatureSensor _secondaryLoopSensor;
    private readonly List<Sensor> _sensors;
    private readonly ReadOnlyCollection<Sensor> _sensorsView;
    private readonly List<ISensorObserver> _observers;
    private readonly ControlRoomProperties _properties;
    private bool _overheatLatched;
    private bool _frozenLatched;

    /// <summary>
    /// Initializes a new instance of the <see cref="ControlRoom"/> class and subscribes every observer to every sensor.
    /// </summary>
    /// <param name="reactor">The reactor context receiving deferred state transition requests.</param>
    /// <param name="coreSensor">The temperature sensor monitoring the reactor core.</param>
    /// <param name="secondaryLoopSensor">The temperature sensor monitoring the secondary loop.</param>
    /// <param name="additionalSensors">Optional additional sensors monitored by the control room.</param>
    /// <param name="observers">The observers subscribed to all sensors owned by this control room.</param>
    /// <param name="properties">The validated entry temperature thresholds.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when any argument or any element inside <paramref name="additionalSensors"/> or <paramref name="observers"/>
    /// is <see langword="null"/>.
    /// </exception>
    public ControlRoom(
        Reactor reactor,
        TemperatureSensor coreSensor,
        TemperatureSensor secondaryLoopSensor,
        IEnumerable<Sensor> additionalSensors,
        IEnumerable<ISensorObserver> observers,
        ControlRoomProperties properties)
    {
        ArgumentNullException.ThrowIfNull(reactor);
        ArgumentNullException.ThrowIfNull(coreSensor);
        ArgumentNullException.ThrowIfNull(secondaryLoopSensor);
        ArgumentNullException.ThrowIfNull(additionalSensors);
        ArgumentNullException.ThrowIfNull(observers);
        ArgumentNullException.ThrowIfNull(properties);

        var copiedSensors = new List<Sensor>();
        var seenSensors = new HashSet<Sensor>(ReferenceEqualityComparer.Instance);

        void AddUniqueSensor(Sensor sensor)
        {
            if (seenSensors.Add(sensor))
            {
                copiedSensors.Add(sensor);
            }
        }

        AddUniqueSensor(coreSensor);
        AddUniqueSensor(secondaryLoopSensor);

        foreach (Sensor? sensor in additionalSensors)
        {
            ArgumentNullException.ThrowIfNull(sensor, nameof(additionalSensors));
            AddUniqueSensor(sensor);
        }

        var copiedObservers = new List<ISensorObserver>();
        foreach (ISensorObserver? observer in observers)
        {
            ArgumentNullException.ThrowIfNull(observer, nameof(observers));
            copiedObservers.Add(observer);
        }

        foreach (Sensor sensor in copiedSensors)
        {
            foreach (ISensorObserver observer in copiedObservers)
            {
                sensor.Subscribe(observer);
            }
        }

        _reactor = reactor;
        _coreSensor = coreSensor;
        _secondaryLoopSensor = secondaryLoopSensor;
        _sensors = copiedSensors;
        _sensorsView = _sensors.AsReadOnly();
        _observers = copiedObservers;
        _properties = properties;
    }

    /// <summary>
    /// Returns a read-only view of all sensors monitored by the control room, including both temperature sensors.
    /// </summary>
    /// <returns>An immutable read-only list wrapper that cannot be cast to <see cref="List{T}"/>.</returns>
    public IReadOnlyList<Sensor> GetSensors() => _sensorsView;

    /// <summary>
    /// Measures and notifies all sensors, then evaluates overheat and frozen-loop transition rules.
    /// Non-positive durations perform no action.
    /// </summary>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in simulation seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="fixedDtSeconds"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public void StepControlSystems(double fixedDtSeconds)
    {
        if (!double.IsFinite(fixedDtSeconds))
        {
            throw new ArgumentOutOfRangeException(
                nameof(fixedDtSeconds),
                fixedDtSeconds,
                "fixedDtSeconds must be a finite number.");
        }

        if (fixedDtSeconds <= 0.0)
        {
            return;
        }

        for (int i = 0; i < _sensors.Count; i++)
        {
            _sensors[i].Measure();
            _sensors[i].Notify();
        }

        EvaluateRule(
            _coreSensor.MeasuredValue >= _properties.OverheatEntryTemperatureC,
            ReactorStateNames.OverheatingAlert,
            ref _overheatLatched);

        EvaluateRule(
            _secondaryLoopSensor.MeasuredValue < _properties.FrozenEntryTemperatureC,
            ReactorStateNames.FrozenLoop,
            ref _frozenLatched);
    }

    private void EvaluateRule(bool condition, string targetStateName, ref bool latched)
    {
        if (!condition)
        {
            latched = false;
            return;
        }

        IReactorState targetState = _reactor.GetState(targetStateName);
        if (ReferenceEquals(_reactor.CurrentState, targetState))
        {
            latched = true;
            return;
        }

        if (_reactor.CurrentState.SafetyPriority > targetState.SafetyPriority)
        {
            latched = false;
        }

        if (!latched)
        {
            _reactor.SetState(targetState);
        }
    }
}