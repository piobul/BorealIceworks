namespace BorealIceworks.Core.Power;

/// <summary>
/// Immutable, validated electrical power grid parameters loaded from <c>data/physics.json</c> (D7, D9, D28).
/// </summary>
public sealed record PowerGridProperties
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="PowerGridProperties"/> record.
    /// </summary>
    /// <param name="propulsionMotorPriority">The non-negative load-shedding priority for propulsion motors.</param>
    /// <param name="propulsionMotorDefaultDemandMw">The default non-negative power demand for propulsion motors in MW.</param>
    /// <param name="radarPriority">The non-negative load-shedding priority for radar systems.</param>
    /// <param name="radarBasePowerMw">The non-negative passive power demand for radar systems in MW.</param>
    /// <param name="radarActiveScanPowerMw">The non-negative power demand for radar systems during active scan in MW.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any priority or power value is negative, or when any power value is <see cref="double.NaN"/> or infinite.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="radarActiveScanPowerMw"/> is less than <paramref name="radarBasePowerMw"/>.
    /// </exception>
    public PowerGridProperties(
        int propulsionMotorPriority,
        double propulsionMotorDefaultDemandMw,
        int radarPriority,
        double radarBasePowerMw,
        double radarActiveScanPowerMw)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(propulsionMotorPriority);
        ThrowIfNotFinite(propulsionMotorDefaultDemandMw, nameof(propulsionMotorDefaultDemandMw));
        ArgumentOutOfRangeException.ThrowIfNegative(propulsionMotorDefaultDemandMw);
        ArgumentOutOfRangeException.ThrowIfNegative(radarPriority);
        ThrowIfNotFinite(radarBasePowerMw, nameof(radarBasePowerMw));
        ArgumentOutOfRangeException.ThrowIfNegative(radarBasePowerMw);
        ThrowIfNotFinite(radarActiveScanPowerMw, nameof(radarActiveScanPowerMw));
        ArgumentOutOfRangeException.ThrowIfNegative(radarActiveScanPowerMw);

        if (radarActiveScanPowerMw < radarBasePowerMw)
        {
            throw new ArgumentException(
                "radarActiveScanPowerMw must be greater than or equal to radarBasePowerMw.",
                nameof(radarActiveScanPowerMw));
        }

        PropulsionMotorPriority = propulsionMotorPriority;
        PropulsionMotorDefaultDemandMw = propulsionMotorDefaultDemandMw;
        RadarPriority = radarPriority;
        RadarBasePowerMw = radarBasePowerMw;
        RadarActiveScanPowerMw = radarActiveScanPowerMw;
    }

    /// <summary>
    /// Gets the load-shedding priority for propulsion motors.
    /// </summary>
    public int PropulsionMotorPriority { get; }

    /// <summary>
    /// Gets the default electrical power demand for propulsion motors in MW.
    /// </summary>
    public double PropulsionMotorDefaultDemandMw { get; }

    /// <summary>
    /// Gets the load-shedding priority for radar systems.
    /// </summary>
    public int RadarPriority { get; }

    /// <summary>
    /// Gets the passive electrical power demand for radar systems in MW.
    /// </summary>
    public double RadarBasePowerMw { get; }

    /// <summary>
    /// Gets the active-scan electrical power demand for radar systems in MW.
    /// </summary>
    public double RadarActiveScanPowerMw { get; }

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