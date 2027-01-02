namespace BorealIceworks.Core.Cooling;

/// <summary>
/// Transfers thermal power from the primary coolant loop to the secondary steam loop (D26).
/// </summary>
public sealed class SteamGenerator
{
    private readonly SecondaryLoop _secondaryLoop;
    private readonly CoolingProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="SteamGenerator"/> class.
    /// </summary>
    /// <param name="secondaryLoop">The secondary loop receiving transferred heat.</param>
    /// <param name="properties">The validated cooling properties.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="secondaryLoop"/> or <paramref name="properties"/> is <see langword="null"/>.
    /// </exception>
    public SteamGenerator(SecondaryLoop secondaryLoop, CoolingProperties properties)
    {
        ArgumentNullException.ThrowIfNull(secondaryLoop);
        ArgumentNullException.ThrowIfNull(properties);

        _secondaryLoop = secondaryLoop;
        _properties = properties;
    }

    /// <summary>
    /// Gets the secondary loop connected to this steam generator.
    /// </summary>
    public SecondaryLoop SecondaryLoop => _secondaryLoop;

    /// <summary>
    /// Transfers heat from <paramref name="primary"/> to <see cref="SecondaryLoop"/> via explicit Euler.
    /// </summary>
    /// <param name="primary">The primary loop supplying heat.</param>
    /// <param name="dt">The time step duration in seconds.</param>
    /// <returns>The thermal power transferred in MW.</returns>
    public double TransferHeatMw(PrimaryLoop primary, double dt)
    {
        ArgumentNullException.ThrowIfNull(primary);
        if (!double.IsFinite(dt))
        {
            throw new ArgumentOutOfRangeException(nameof(dt), dt, "dt must be a finite number.");
        }

        if (dt <= 0.0)
        {
            return 0.0;
        }

        double deltaT = Math.Max(0.0, primary.CoolantTemperatureC - _secondaryLoop.TemperatureC);
        double heatMw = _properties.SteamGeneratorHeatTransferMwPerC * deltaT;

        if (heatMw <= 0.0)
        {
            return 0.0;
        }

        primary.ReleaseHeat(heatMw, dt);
        _secondaryLoop.AddHeat(heatMw, dt);

        return heatMw;
    }
}