namespace BorealIceworks.Core.Fuels;

/// <summary>
/// Immutable physical properties defining fuel thermal output and waste characteristics (D2, D7, D21).
/// </summary>
public sealed record FuelProperties
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="FuelProperties"/> record.
    /// </summary>
    /// <param name="specificPowerMwPerKg">The thermal power produced per kilogram of fissile material, in megawatts per kilogram.</param>
    /// <param name="wasteActivityBqPerKg">The initial radioactive waste activity generated per kilogram of consumed fuel, in becquerels per kilogram.</param>
    /// <param name="wasteHalfLifeSeconds">The radioactive waste half-life in simulation seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any value is <see cref="double.NaN"/> or infinite,
    /// when <paramref name="specificPowerMwPerKg"/> or <paramref name="wasteHalfLifeSeconds"/> is less than or equal to zero,
    /// or when <paramref name="wasteActivityBqPerKg"/> is negative.
    /// </exception>
    public FuelProperties(
        double specificPowerMwPerKg,
        double wasteActivityBqPerKg,
        double wasteHalfLifeSeconds)
    {
        ThrowIfNotFinite(specificPowerMwPerKg, nameof(specificPowerMwPerKg));
        ThrowIfNotFinite(wasteActivityBqPerKg, nameof(wasteActivityBqPerKg));
        ThrowIfNotFinite(wasteHalfLifeSeconds, nameof(wasteHalfLifeSeconds));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(specificPowerMwPerKg);
        ArgumentOutOfRangeException.ThrowIfNegative(wasteActivityBqPerKg);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(wasteHalfLifeSeconds);

        SpecificPowerMwPerKg = specificPowerMwPerKg;
        WasteActivityBqPerKg = wasteActivityBqPerKg;
        WasteHalfLifeSeconds = wasteHalfLifeSeconds;
    }

    /// <summary>
    /// Gets the thermal power produced per kilogram of fissile material, in megawatts per kilogram.
    /// </summary>
    public double SpecificPowerMwPerKg { get; }

    /// <summary>
    /// Gets the initial radioactive waste activity generated per kilogram of consumed fuel, in becquerels per kilogram.
    /// </summary>
    public double WasteActivityBqPerKg { get; }

    /// <summary>
    /// Gets the radioactive waste half-life in simulation seconds.
    /// </summary>
    public double WasteHalfLifeSeconds { get; }

    private static void ThrowIfNotFinite(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"{paramName} must be a finite number.");
        }
    }
}