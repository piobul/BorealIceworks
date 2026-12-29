namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Immutable, validated thermal properties for a reactor fuel rod loaded from configuration (D2, D7, D22).
/// </summary>
public sealed record FuelRodProperties
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="FuelRodProperties"/> record.
    /// </summary>
    /// <param name="heatCapacityMjPerC">The thermal heat capacity in megajoules per degree Celsius (strictly positive).</param>
    /// <param name="initialTemperatureC">The initial rod temperature in degrees Celsius within [<paramref name="minTemperatureC"/>, <paramref name="maxTemperatureC"/>].</param>
    /// <param name="minTemperatureC">The minimum allowed rod temperature in degrees Celsius.</param>
    /// <param name="maxTemperatureC">The maximum allowed rod temperature in degrees Celsius.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any value is <see cref="double.NaN"/> or infinite,
    /// when <paramref name="heatCapacityMjPerC"/> is less than or equal to zero,
    /// or when <paramref name="initialTemperatureC"/> is outside [<paramref name="minTemperatureC"/>, <paramref name="maxTemperatureC"/>].
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="minTemperatureC"/> is not less than <paramref name="maxTemperatureC"/>.
    /// </exception>
    public FuelRodProperties(
        double heatCapacityMjPerC,
        double initialTemperatureC,
        double minTemperatureC,
        double maxTemperatureC)
    {
        ThrowIfNotFinite(heatCapacityMjPerC, nameof(heatCapacityMjPerC));
        ThrowIfNotFinite(initialTemperatureC, nameof(initialTemperatureC));
        ThrowIfNotFinite(minTemperatureC, nameof(minTemperatureC));
        ThrowIfNotFinite(maxTemperatureC, nameof(maxTemperatureC));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heatCapacityMjPerC);

        if (minTemperatureC >= maxTemperatureC)
        {
            throw new ArgumentException(
                "MinTemperatureC must be less than MaxTemperatureC.",
                nameof(minTemperatureC));
        }

        if (initialTemperatureC < minTemperatureC || initialTemperatureC > maxTemperatureC)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialTemperatureC),
                initialTemperatureC,
                "InitialTemperatureC must be within the inclusive interval [MinTemperatureC, MaxTemperatureC].");
        }

        HeatCapacityMjPerC = heatCapacityMjPerC;
        InitialTemperatureC = initialTemperatureC;
        MinTemperatureC = minTemperatureC;
        MaxTemperatureC = maxTemperatureC;
    }

    /// <summary>
    /// Gets the thermal heat capacity in megajoules per degree Celsius.
    /// </summary>
    public double HeatCapacityMjPerC { get; }

    /// <summary>
    /// Gets the initial rod temperature in degrees Celsius.
    /// </summary>
    public double InitialTemperatureC { get; }

    /// <summary>
    /// Gets the minimum allowed rod temperature in degrees Celsius.
    /// </summary>
    public double MinTemperatureC { get; }

    /// <summary>
    /// Gets the maximum allowed rod temperature in degrees Celsius.
    /// </summary>
    public double MaxTemperatureC { get; }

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