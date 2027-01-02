namespace BorealIceworks.Core.Power;

/// <summary>
/// Condenses steam from the secondary loop and reports the corresponding thermal power in MW (D27).
/// </summary>
public sealed class Condenser
{
    private readonly PowerConversionProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="Condenser"/> class.
    /// </summary>
    /// <param name="properties">The validated power conversion properties.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="properties"/> is <see langword="null"/>.
    /// </exception>
    public Condenser(PowerConversionProperties properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        _properties = properties;
    }

    /// <summary>
    /// Gets the condenser cooling water temperature in degrees Celsius.
    /// </summary>
    public double CoolingWaterTemperatureC => _properties.CondenserCoolingWaterTemperatureC;

    /// <summary>
    /// Calculates the thermal power released by condensing <paramref name="steamFlowKgPerSec"/> in MW.
    /// Non-positive <paramref name="dt"/> produces no effect and returns <c>0.0</c>.
    /// </summary>
    /// <param name="steamFlowKgPerSec">The non-negative steam mass flow rate in kg/s.</param>
    /// <param name="dt">The time step duration in simulation seconds.</param>
    /// <returns>The thermal power released in MW.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="steamFlowKgPerSec"/> is non-finite or negative,
    /// or when <paramref name="dt"/> is non-finite.
    /// </exception>
    public double Condense(double steamFlowKgPerSec, double dt)
    {
        if (!double.IsFinite(steamFlowKgPerSec))
        {
            throw new ArgumentOutOfRangeException(
                nameof(steamFlowKgPerSec),
                steamFlowKgPerSec,
                "steamFlowKgPerSec must be a finite number.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(steamFlowKgPerSec);

        if (!double.IsFinite(dt))
        {
            throw new ArgumentOutOfRangeException(nameof(dt), dt, "dt must be a finite number.");
        }

        if (dt <= 0.0 || steamFlowKgPerSec == 0.0)
        {
            return 0.0;
        }

        return steamFlowKgPerSec * _properties.SteamLatentHeatMjPerKg;
    }
}