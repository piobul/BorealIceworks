namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Immutable per-step thermal and environmental context passed to <see cref="IReactorState.UpdatePhysics"/> (D2, D13, D20).
/// </summary>
public sealed record ReactorContext
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="ReactorContext"/> record.
    /// </summary>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in simulation seconds.</param>
    /// <param name="ambientTemperatureC">The ambient temperature in degrees Celsius.</param>
    /// <param name="heatRemovedMw">The thermal power removed by cooling systems in megawatts (non-negative).</param>
    /// <param name="secondaryLoopTemperatureC">The secondary loop temperature in degrees Celsius.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any value is <see cref="double.NaN"/> or infinite, or when <paramref name="heatRemovedMw"/> is negative.
    /// </exception>
    public ReactorContext(
        double fixedDtSeconds,
        double ambientTemperatureC,
        double heatRemovedMw,
        double secondaryLoopTemperatureC)
    {
        ThrowIfNotFinite(fixedDtSeconds, nameof(fixedDtSeconds));
        ThrowIfNotFinite(ambientTemperatureC, nameof(ambientTemperatureC));
        ThrowIfNotFinite(heatRemovedMw, nameof(heatRemovedMw));
        ThrowIfNotFinite(secondaryLoopTemperatureC, nameof(secondaryLoopTemperatureC));

        if (heatRemovedMw < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(heatRemovedMw),
                heatRemovedMw,
                "heatRemovedMw must be a non-negative number.");
        }

        FixedDtSeconds = fixedDtSeconds;
        AmbientTemperatureC = ambientTemperatureC;
        HeatRemovedMw = heatRemovedMw;
        SecondaryLoopTemperatureC = secondaryLoopTemperatureC;
    }

    /// <summary>
    /// Gets the fixed simulation step duration in simulation seconds.
    /// </summary>
    public double FixedDtSeconds { get; }

    /// <summary>
    /// Gets the ambient temperature in degrees Celsius.
    /// </summary>
    public double AmbientTemperatureC { get; }

    /// <summary>
    /// Gets the thermal power removed by cooling systems in megawatts.
    /// </summary>
    public double HeatRemovedMw { get; }

    /// <summary>
    /// Gets the secondary loop temperature in degrees Celsius.
    /// </summary>
    public double SecondaryLoopTemperatureC { get; }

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