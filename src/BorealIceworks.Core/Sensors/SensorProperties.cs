namespace BorealIceworks.Core.Sensors;

/// <summary>
/// Immutable configuration bounds and conversion factors for sensor readings (D24).
/// </summary>
public sealed record SensorProperties
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SensorProperties"/> record.
    /// </summary>
    public SensorProperties(
        double minTemperatureC,
        double maxTemperatureC,
        double basePressureBar,
        double pressureBarPerC,
        double maxPressureBar,
        double backgroundRadiationMicroSvPerHour,
        double radiationPerMw,
        double maxRadiationMicroSvPerHour)
    {
        ValidateFinite(minTemperatureC, nameof(minTemperatureC));
        ValidateFinite(maxTemperatureC, nameof(maxTemperatureC));
        if (maxTemperatureC < minTemperatureC)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxTemperatureC),
                maxTemperatureC,
                "maxTemperatureC must be greater than or equal to minTemperatureC.");
        }

        ValidateFinite(basePressureBar, nameof(basePressureBar));
        ValidateNonNegativeFinite(pressureBarPerC, nameof(pressureBarPerC));
        ValidateNonNegativeFinite(maxPressureBar, nameof(maxPressureBar));

        ValidateNonNegativeFinite(backgroundRadiationMicroSvPerHour, nameof(backgroundRadiationMicroSvPerHour));
        ValidateNonNegativeFinite(radiationPerMw, nameof(radiationPerMw));
        ValidateNonNegativeFinite(maxRadiationMicroSvPerHour, nameof(maxRadiationMicroSvPerHour));

        MinTemperatureC = minTemperatureC;
        MaxTemperatureC = maxTemperatureC;
        BasePressureBar = basePressureBar;
        PressureBarPerC = pressureBarPerC;
        MaxPressureBar = maxPressureBar;
        BackgroundRadiationMicroSvPerHour = backgroundRadiationMicroSvPerHour;
        RadiationPerMw = radiationPerMw;
        MaxRadiationMicroSvPerHour = maxRadiationMicroSvPerHour;
    }

    /// <summary>Gets the minimum allowed temperature reading in degrees Celsius.</summary>
    public double MinTemperatureC { get; }

    /// <summary>Gets the maximum allowed temperature reading in degrees Celsius.</summary>
    public double MaxTemperatureC { get; }

    /// <summary>Gets the baseline pressure offset in bar.</summary>
    public double BasePressureBar { get; }

    /// <summary>Gets the pressure gain per degree Celsius above 0 °C.</summary>
    public double PressureBarPerC { get; }

    /// <summary>Gets the maximum allowed pressure reading in bar.</summary>
    public double MaxPressureBar { get; }

    /// <summary>Gets the background radiation level in microsieverts per hour.</summary>
    public double BackgroundRadiationMicroSvPerHour { get; }

    /// <summary>Gets the radiation gain per thermal megawatt in microsieverts per hour.</summary>
    public double RadiationPerMw { get; }

    /// <summary>Gets the maximum allowed radiation reading in microsieverts per hour.</summary>
    public double MaxRadiationMicroSvPerHour { get; }

    private static void ValidateFinite(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} must be finite.");
        }
    }

    private static void ValidateNonNegativeFinite(double value, string paramName)
    {
        if (!double.IsFinite(value) || value < 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} must be finite and non-negative.");
        }
    }
}