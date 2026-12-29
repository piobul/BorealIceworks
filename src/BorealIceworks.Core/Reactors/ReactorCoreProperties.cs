namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Immutable, validated physical parameters governing reactor core iodine-xenon kinetics and spent rod unloading (D22).
/// </summary>
public sealed record ReactorCoreProperties
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="ReactorCoreProperties"/> record.
    /// </summary>
    /// <param name="iodineTauSeconds">The iodine-135 decay time constant in simulation seconds (must be greater than zero).</param>
    /// <param name="xenonTauSeconds">The xenon-135 decay time constant in simulation seconds (must be greater than zero).</param>
    /// <param name="xenonSourceRatio">The normalized xenon source coefficient from iodine decay in [0, 1].</param>
    /// <param name="xenonBurnoffBaseRatio">The baseline xenon removal ratio at zero power in (0, 1].</param>
    /// <param name="xenonMaxPowerPenalty">The maximum fractional thermal power reduction at full xenon poisoning in [0, 1].</param>
    /// <param name="spentFuelRatio">The remaining fuel mass fraction threshold at or below which a rod is considered spent, in [0, 1].</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any value is non-finite, time constants are non-positive,
    /// <paramref name="xenonBurnoffBaseRatio"/> is outside (0, 1],
    /// or any other ratio is outside [0, 1].
    /// </exception>
    public ReactorCoreProperties(
        double iodineTauSeconds,
        double xenonTauSeconds,
        double xenonSourceRatio,
        double xenonBurnoffBaseRatio,
        double xenonMaxPowerPenalty,
        double spentFuelRatio)
    {
        ThrowIfNotFinite(iodineTauSeconds, nameof(iodineTauSeconds));
        ThrowIfNotFinite(xenonTauSeconds, nameof(xenonTauSeconds));
        ThrowIfNotFinite(xenonSourceRatio, nameof(xenonSourceRatio));
        ThrowIfNotFinite(xenonBurnoffBaseRatio, nameof(xenonBurnoffBaseRatio));
        ThrowIfNotFinite(xenonMaxPowerPenalty, nameof(xenonMaxPowerPenalty));
        ThrowIfNotFinite(spentFuelRatio, nameof(spentFuelRatio));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(iodineTauSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(xenonTauSeconds);
        ThrowIfOutsideUnitInterval(xenonSourceRatio, nameof(xenonSourceRatio));

        if (xenonBurnoffBaseRatio <= 0.0 || xenonBurnoffBaseRatio > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(xenonBurnoffBaseRatio),
                xenonBurnoffBaseRatio,
                "xenonBurnoffBaseRatio must be a finite value in the interval (0, 1].");
        }

        ThrowIfOutsideUnitInterval(xenonMaxPowerPenalty, nameof(xenonMaxPowerPenalty));
        ThrowIfOutsideUnitInterval(spentFuelRatio, nameof(spentFuelRatio));

        IodineTauSeconds = iodineTauSeconds;
        XenonTauSeconds = xenonTauSeconds;
        XenonSourceRatio = xenonSourceRatio;
        XenonBurnoffBaseRatio = xenonBurnoffBaseRatio;
        XenonMaxPowerPenalty = xenonMaxPowerPenalty;
        SpentFuelRatio = spentFuelRatio;
    }

    /// <summary>
    /// Gets the iodine-135 decay time constant in simulation seconds.
    /// </summary>
    public double IodineTauSeconds { get; }

    /// <summary>
    /// Gets the xenon-135 decay time constant in simulation seconds.
    /// </summary>
    public double XenonTauSeconds { get; }

    /// <summary>
    /// Gets the normalized xenon source coefficient from iodine decay in [0, 1].
    /// </summary>
    public double XenonSourceRatio { get; }

    /// <summary>
    /// Gets the baseline xenon removal ratio at zero power in (0, 1].
    /// </summary>
    public double XenonBurnoffBaseRatio { get; }

    /// <summary>
    /// Gets the maximum fractional thermal power reduction at full xenon poisoning in [0, 1].
    /// </summary>
    public double XenonMaxPowerPenalty { get; }

    /// <summary>
    /// Gets the remaining fuel mass fraction threshold at or below which a rod is considered spent, in [0, 1].
    /// </summary>
    public double SpentFuelRatio { get; }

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

    private static void ThrowIfOutsideUnitInterval(double value, string paramName)
    {
        if (value < 0.0 || value > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"{paramName} must be in the interval [0, 1].");
        }
    }
}