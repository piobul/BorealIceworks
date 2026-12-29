namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Scales neutron flux using the efficiency configured for its <see cref="ModeratorType"/> (D22).
/// </summary>
public sealed class Moderator
{
    private readonly double _efficiency;

    /// <summary>
    /// Initializes a new instance of the <see cref="Moderator"/> class.
    /// </summary>
    /// <param name="type">The moderator material type.</param>
    /// <param name="efficiencies">The dictionary mapping moderator types to efficiencies in the interval (0, 1].</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="type"/> is not a defined <see cref="ModeratorType"/> value,
    /// or when the configured efficiency for <paramref name="type"/> is <see cref="double.NaN"/>, infinite, or outside (0, 1].
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="efficiencies"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="efficiencies"/> does not contain an entry for <paramref name="type"/>.
    /// </exception>
    public Moderator(ModeratorType type, IReadOnlyDictionary<ModeratorType, double> efficiencies)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(
                nameof(type),
                type,
                "Moderator type must be a defined enum value.");
        }

        ArgumentNullException.ThrowIfNull(efficiencies);

        if (!efficiencies.TryGetValue(type, out double efficiency))
        {
            throw new ArgumentException(
                $"Moderator efficiencies dictionary does not contain an entry for '{type}'.",
                nameof(efficiencies));
        }

        if (!double.IsFinite(efficiency) || efficiency <= 0.0 || efficiency > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(efficiencies),
                efficiency,
                $"Efficiency for moderator type '{type}' must be a finite value in the interval (0, 1].");
        }

        Type = type;
        _efficiency = efficiency;
    }

    /// <summary>
    /// Gets the moderator material type.
    /// </summary>
    public ModeratorType Type { get; }

    /// <summary>
    /// Applies moderation efficiency to the specified neutron flux.
    /// </summary>
    /// <param name="neutronFlux">The non-negative incident neutron flux.</param>
    /// <returns>The moderated neutron flux equal to <c>neutronFlux * efficiency</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="neutronFlux"/> is negative, <see cref="double.NaN"/>, or infinite.
    /// </exception>
    public double Moderate(double neutronFlux)
    {
        if (!double.IsFinite(neutronFlux) || neutronFlux < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(neutronFlux),
                neutronFlux,
                "Neutron flux must be a finite, non-negative number.");
        }

        return neutronFlux * _efficiency;
    }
}