using System.Collections.ObjectModel;

namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Immutable, validated neutron moderation efficiencies loaded from configuration (D7, D22).
/// </summary>
public sealed record ModeratorProperties
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="ModeratorProperties"/> record.
    /// </summary>
    /// <param name="lightWaterEfficiency">The moderation efficiency for light water in the interval (0, 1].</param>
    /// <param name="heavyWaterEfficiency">The moderation efficiency for heavy water in the interval (0, 1].</param>
    /// <param name="graphiteEfficiency">The moderation efficiency for graphite in the interval (0, 1].</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any efficiency is <see cref="double.NaN"/>, infinite, or outside the half-open interval (0, 1].
    /// </exception>
    public ModeratorProperties(
        double lightWaterEfficiency,
        double heavyWaterEfficiency,
        double graphiteEfficiency)
    {
        ValidateEfficiency(lightWaterEfficiency, nameof(lightWaterEfficiency));
        ValidateEfficiency(heavyWaterEfficiency, nameof(heavyWaterEfficiency));
        ValidateEfficiency(graphiteEfficiency, nameof(graphiteEfficiency));

        LightWaterEfficiency = lightWaterEfficiency;
        HeavyWaterEfficiency = heavyWaterEfficiency;
        GraphiteEfficiency = graphiteEfficiency;
    }

    /// <summary>
    /// Gets the moderation efficiency for <see cref="ModeratorType.LightWater"/> in the interval (0, 1].
    /// </summary>
    public double LightWaterEfficiency { get; }

    /// <summary>
    /// Gets the moderation efficiency for <see cref="ModeratorType.HeavyWater"/> in the interval (0, 1].
    /// </summary>
    public double HeavyWaterEfficiency { get; }

    /// <summary>
    /// Gets the moderation efficiency for <see cref="ModeratorType.Graphite"/> in the interval (0, 1].
    /// </summary>
    public double GraphiteEfficiency { get; }

    /// <summary>
    /// Returns a read-only dictionary mapping each <see cref="ModeratorType"/> to its configured efficiency.
    /// </summary>
    /// <returns>An immutable read-only view of moderator efficiencies by type.</returns>
    public IReadOnlyDictionary<ModeratorType, double> GetEfficiencies() =>
        new ReadOnlyDictionary<ModeratorType, double>(
            new Dictionary<ModeratorType, double>
            {
                [ModeratorType.LightWater] = LightWaterEfficiency,
                [ModeratorType.HeavyWater] = HeavyWaterEfficiency,
                [ModeratorType.Graphite] = GraphiteEfficiency
            });

    private static void ValidateEfficiency(double value, string paramName)
    {
        if (!double.IsFinite(value) || value <= 0.0 || value > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"{paramName} must be a finite value in the interval (0, 1].");
        }
    }
}