namespace BorealIceworks.Core.Fuels;

/// <summary>
/// Represents mixed-oxide (MOX) nuclear fuel containing both enriched uranium and plutonium (D11, D21).
/// </summary>
public sealed class MOXFuel : Fuel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MOXFuel"/> class.
    /// </summary>
    /// <param name="massKg">The initial fuel mass in kilograms.</param>
    /// <param name="enrichmentRatio">The fissile uranium enrichment ratio in the interval (0, 1].</param>
    /// <param name="plutoniumShareRatio">The plutonium share ratio in the interval [0, 1].</param>
    /// <param name="properties">The physical fuel properties.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any numeric argument is non-finite or out of range,
    /// or when <paramref name="enrichmentRatio"/> + <paramref name="plutoniumShareRatio"/> exceeds 1.0.
    /// </exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="properties"/> is <see langword="null"/>.</exception>
    public MOXFuel(
        double massKg,
        double enrichmentRatio,
        double plutoniumShareRatio,
        FuelProperties properties)
        : base(massKg, enrichmentRatio, properties)
    {
        if (!double.IsFinite(plutoniumShareRatio) || plutoniumShareRatio < 0.0 || plutoniumShareRatio > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(plutoniumShareRatio),
                plutoniumShareRatio,
                "Plutonium share ratio must be a finite value in the interval [0, 1].");
        }

        if (enrichmentRatio + plutoniumShareRatio > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(plutoniumShareRatio),
                plutoniumShareRatio,
                "Sum of enrichment ratio and plutonium share ratio must not exceed 1.0.");
        }

        PlutoniumShareRatio = plutoniumShareRatio;
    }

    /// <summary>
    /// Gets the plutonium share ratio in the interval [0, 1].
    /// </summary>
    public double PlutoniumShareRatio { get; }

    /// <inheritdoc />
    public override double GetThermalPowerMw() =>
        MassKg * Properties.SpecificPowerMwPerKg * (EnrichmentRatio + PlutoniumShareRatio);
}