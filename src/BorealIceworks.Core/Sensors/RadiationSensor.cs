namespace BorealIceworks.Core.Sensors;

/// <summary>Measures radiation derived from thermal power in microsieverts per hour (µSv/h).</summary>
public sealed class RadiationSensor : Sensor
{
    private readonly SensorProperties _properties;

    /// <summary>Initializes a new instance of the <see cref="RadiationSensor"/> class.</summary>
    public RadiationSensor(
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
            (properties ?? throw new ArgumentNullException(nameof(properties))).MaxRadiationMicroSvPerHour)
    {
        _properties = properties;
    }

    /// <inheritdoc />
    public override double Measure() =>
        MeasureWithFormula(
            powerMw => _properties.BackgroundRadiationMicroSvPerHour + _properties.RadiationPerMw * Math.Max(0.0, powerMw),
            0.0);
}