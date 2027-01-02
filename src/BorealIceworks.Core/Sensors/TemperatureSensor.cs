namespace BorealIceworks.Core.Sensors;

/// <summary>Measures core or loop temperature in degrees Celsius (°C).</summary>
public sealed class TemperatureSensor : Sensor
{
    /// <summary>Initializes a new instance of the <see cref="TemperatureSensor"/> class.</summary>
    public TemperatureSensor(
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
            (properties ?? throw new ArgumentNullException(nameof(properties))).MinTemperatureC,
            properties.MaxTemperatureC)
    {
    }

    /// <inheritdoc />
    public override double Measure() => MeasureWithFormula(static tempC => tempC, double.NegativeInfinity);
}