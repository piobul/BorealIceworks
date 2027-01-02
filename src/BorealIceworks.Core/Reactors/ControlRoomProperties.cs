namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Immutable entry temperature thresholds used by <see cref="ControlRoom"/> to request reactor state transitions (D25).
/// </summary>
public sealed record ControlRoomProperties
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="ControlRoomProperties"/> record.
    /// </summary>
    /// <param name="overheatEntryTemperatureC">
    /// The core temperature threshold in degrees Celsius at or above which overheating alert is requested.
    /// </param>
    /// <param name="frozenEntryTemperatureC">
    /// The secondary loop temperature threshold in degrees Celsius below which frozen loop state is requested.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="overheatEntryTemperatureC"/> or <paramref name="frozenEntryTemperatureC"/>
    /// is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public ControlRoomProperties(double overheatEntryTemperatureC, double frozenEntryTemperatureC)
    {
        ThrowIfNotFinite(overheatEntryTemperatureC, nameof(overheatEntryTemperatureC));
        ThrowIfNotFinite(frozenEntryTemperatureC, nameof(frozenEntryTemperatureC));

        OverheatEntryTemperatureC = overheatEntryTemperatureC;
        FrozenEntryTemperatureC = frozenEntryTemperatureC;
    }

    /// <summary>
    /// Gets the core temperature threshold in degrees Celsius at or above which overheating alert is requested.
    /// </summary>
    public double OverheatEntryTemperatureC { get; }

    /// <summary>
    /// Gets the secondary loop temperature threshold in degrees Celsius below which frozen loop state is requested.
    /// </summary>
    public double FrozenEntryTemperatureC { get; }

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