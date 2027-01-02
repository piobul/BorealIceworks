using BorealIceworks.Core.Common;

namespace BorealIceworks.Core.Sensors;

/// <summary>
/// Base publisher in the Observer pattern representing a reactor/plant sensor with fault injection (D4, D24).
/// </summary>
public abstract class Sensor
{
    private readonly Func<double> _source;
    private readonly double _minReading;
    private readonly double _maxReading;
    private readonly List<ISensorObserver> _observers = [];
    private double _faultBiasOffset;

    /// <summary>
    /// Initializes a new instance of the <see cref="Sensor"/> class.
    /// </summary>
    protected Sensor(
        int id,
        string name,
        Func<double> source,
        double alarmThreshold,
        double minReading,
        double maxReading)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(source);

        if (!double.IsFinite(alarmThreshold))
        {
            throw new ArgumentOutOfRangeException(nameof(alarmThreshold), alarmThreshold, "Alarm threshold must be finite.");
        }

        if (!double.IsFinite(minReading) || !double.IsFinite(maxReading) || maxReading < minReading)
        {
            throw new ArgumentOutOfRangeException(nameof(maxReading), maxReading, "Reading bounds must be finite and ordered.");
        }

        Id = id;
        Name = name;
        _source = source;
        AlarmThreshold = alarmThreshold;
        _minReading = minReading;
        _maxReading = maxReading;
        MeasuredValue = minReading;
    }

    /// <summary>Gets the sensor identifier.</summary>
    public int Id { get; }

    /// <summary>Gets the sensor display name.</summary>
    public string Name { get; }

    /// <summary>Gets the configured alarm threshold.</summary>
    public double AlarmThreshold { get; }

    /// <summary>Gets the most recently measured sensor value.</summary>
    public double MeasuredValue { get; private set; }

    /// <summary>Gets a value indicating whether a fault is currently injected.</summary>
    public bool IsFaulty { get; private set; }

    /// <summary>Subscribes an observer if it is not already registered.</summary>
    public void Subscribe(ISensorObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    /// <summary>Unsubscribes an observer if registered.</summary>
    public void Unsubscribe(ISensorObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        _observers.Remove(observer);
    }

    /// <summary>Notifies all currently subscribed observers using a snapshot copy.</summary>
    public void Notify()
    {
        if (_observers.Count == 0)
        {
            return;
        }

        ISensorObserver[] snapshot = [.. _observers];
        for (int i = 0; i < snapshot.Length; i++)
        {
            snapshot[i].Update(this);
        }
    }

    /// <summary>Injects a constant fault bias offset into subsequent measurements.</summary>
    public void InjectFault(double biasOffset)
    {
        if (!double.IsFinite(biasOffset))
        {
            throw new ArgumentOutOfRangeException(nameof(biasOffset), biasOffset, "Bias offset must be finite.");
        }

        IsFaulty = true;
        _faultBiasOffset = biasOffset;
    }

    /// <summary>Clears any injected fault and restores normal measurement behavior.</summary>
    public void Repair()
    {
        IsFaulty = false;
        _faultBiasOffset = 0.0;
    }

    /// <summary>Samples, transforms, faults, clamps, and stores the new reading without notifying observers.</summary>
    public abstract double Measure();

    /// <summary>Applies a raw formula evaluation, fault bias, and clamping to the sensor bounds.</summary>
    protected double MeasureWithFormula(Func<double, double> formula, double minClamp)
    {
        ArgumentNullException.ThrowIfNull(formula);

        double rawSource = _source();
        if (double.IsNaN(rawSource))
        {
            MeasuredValue = _maxReading;
            return MeasuredValue;
        }

        double value = formula(rawSource);
        if (double.IsNaN(value))
        {
            MeasuredValue = _maxReading;
            return MeasuredValue;
        }

        if (IsFaulty)
        {
            value += _faultBiasOffset;
        }

        double effectiveMin = Math.Max(_minReading, minClamp);
        MeasuredValue = MathUtil.Clamp(value, effectiveMin, _maxReading);
        return MeasuredValue;
    }
}