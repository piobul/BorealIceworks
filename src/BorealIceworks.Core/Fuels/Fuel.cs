namespace BorealIceworks.Core.Fuels;

/// <summary>
/// Base abstraction for nuclear fuel batches supporting burnup and radioactive waste generation (D2, D11, D21, D22).
/// </summary>
public abstract class Fuel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Fuel"/> class.
    /// </summary>
    /// <param name="massKg">The initial fuel mass in kilograms (non-negative).</param>
    /// <param name="enrichmentRatio">The fissile uranium enrichment ratio in the half-open interval (0, 1].</param>
    /// <param name="properties">The physical properties governing thermal output and waste characteristics.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="massKg"/> is negative or non-finite,
    /// or when <paramref name="enrichmentRatio"/> is non-finite or outside (0, 1].
    /// </exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="properties"/> is <see langword="null"/>.</exception>
    protected Fuel(double massKg, double enrichmentRatio, FuelProperties properties)
    {
        if (!double.IsFinite(massKg) || massKg < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(massKg),
                massKg,
                "Fuel mass must be a finite, non-negative number.");
        }

        if (!double.IsFinite(enrichmentRatio) || enrichmentRatio <= 0.0 || enrichmentRatio > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(enrichmentRatio),
                enrichmentRatio,
                "Enrichment ratio must be a finite value in the interval (0, 1].");
        }

        ArgumentNullException.ThrowIfNull(properties);

        MassKg = massKg;
        InitialMassKg = massKg;
        EnrichmentRatio = enrichmentRatio;
        Properties = properties;
    }

    /// <summary>
    /// Gets the remaining fuel mass in kilograms.
    /// </summary>
    public double MassKg { get; private set; }

    /// <summary>
    /// Gets the initial fuel mass in kilograms.
    /// </summary>
    public double InitialMassKg { get; }

    /// <summary>
    /// Gets a value indicating whether the fuel batch is fully depleted (<see cref="MassKg"/> is less than or equal to zero).
    /// </summary>
    public bool IsDepleted => MassKg <= 0.0;

    /// <summary>
    /// Gets the fissile uranium enrichment ratio in the interval (0, 1].
    /// </summary>
    public double EnrichmentRatio { get; }

    /// <summary>
    /// Gets the injected physical properties of this fuel.
    /// </summary>
    protected FuelProperties Properties { get; }

    /// <summary>
    /// Gets the thermal energy released per kilogram of consumed fuel, in megajoules per kilogram.
    /// </summary>
    protected internal double EnergyMjPerKg => Properties.EnergyMjPerKg;

    /// <summary>
    /// Gets the xenon poisoning buildup multiplier for this fuel.
    /// </summary>
    protected internal double XenonBuildupFactor => Properties.XenonBuildupFactor;

    /// <summary>
    /// Computes the current unmoderated thermal power output of the remaining fuel mass, in megawatts (MWt).
    /// </summary>
    /// <returns>The thermal power in megawatts.</returns>
    public abstract double GetThermalPowerMw();

    /// <summary>
    /// Consumes up to <paramref name="massKg"/> from this fuel batch and returns the resulting radioactive waste.
    /// </summary>
    /// <param name="massKg">The requested mass to consume in kilograms.</param>
    /// <returns>
    /// A <see cref="RadioactiveWaste"/> instance representing the consumed mass (clamped to available fuel);
    /// zero-mass, zero-activity waste when the batch is empty.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="massKg"/> is negative, <see cref="double.NaN"/>, or infinite.
    /// </exception>
    public RadioactiveWaste Consume(double massKg)
    {
        if (!double.IsFinite(massKg) || massKg < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(massKg),
                massKg,
                "Mass to consume must be a finite, non-negative number.");
        }

        double consumedMassKg = Math.Min(massKg, MassKg);
        MassKg -= consumedMassKg;
        double activityBq = consumedMassKg * Properties.WasteActivityBqPerKg;

        return new RadioactiveWaste(consumedMassKg, activityBq, Properties.WasteHalfLifeSeconds);
    }
}