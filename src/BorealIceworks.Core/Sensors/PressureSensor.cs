namespace BorealIceworks.Core.Sensors;

/// <summary>Measures primary/secondary pressure derived from temperature in bar.</summary>
public sealed class PressureSensor : Sensor
{
    private readonly SensorProperties _properties;

    /// <summary>Initializes a new instance of the <see cref="PressureSensor"/> class.</summary>
    public PressureSensor(
        int id,
        string name,
        Func<double> source,
        double alarmThreshold,
        SensorProperties properties)
        : base(
            id,
            name,
            source,
            alarmThreshold,
            0.0,
            (properties ?? throw new ArgumentNullException(nameof(properties))).MaxPressureBar)
    {
        _properties = properties;
    }

    /// <inheritdoc />
    public override double Measure() =>
        MeasureWithFormula(
            tempC => _properties.BasePressureBar + _properties.PressureBarPerC * Math.Max(0.0, tempC),
            0.0);
}