namespace BorealIceworks.Core.Fuels;

/// <summary>
/// Represents enriched uranium nuclear fuel (D11, D21).
/// </summary>
public sealed class UraniumFuel : Fuel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UraniumFuel"/> class.
    /// </summary>
    /// <param name="massKg">The initial fuel mass in kilograms.</param>
    /// <param name="enrichmentRatio">The fissile enrichment ratio in the interval (0, 1].</param>
    /// <param name="uraniumType">The uranium fuel designation (for example <c>LEU</c>).</param>
    /// <param name="properties">The physical fuel properties.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="massKg"/> or <paramref name="enrichmentRatio"/> is invalid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="properties"/> or <paramref name="uraniumType"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="uraniumType"/> is empty or whitespace.</exception>
    public UraniumFuel(
        double massKg,
        double enrichmentRatio,
        string uraniumType,
        FuelProperties properties)
        : base(massKg, enrichmentRatio, properties)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uraniumType);

        UraniumType = uraniumType;
    }

    /// <summary>
    /// Gets the uranium fuel designation.
    /// </summary>
    public string UraniumType { get; }

    /// <inheritdoc />
    public override double GetThermalPowerMw() =>
        MassKg * Properties.SpecificPowerMwPerKg * EnrichmentRatio;
}