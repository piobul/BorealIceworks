namespace BorealIceworks.Core.Power;

/// <summary>
/// Immutable power allocation record for a single leaf consumer (D9, D13, D28).
/// </summary>
public sealed record PowerDistributionEntry
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="PowerDistributionEntry"/> record.
    /// </summary>
    /// <param name="name">The display name of the leaf consumer.</param>
    /// <param name="requiredMw">The non-negative finite power demanded in megawatts.</param>
    /// <param name="allocatedMw">The non-negative finite power allocated in megawatts.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="requiredMw"/> or <paramref name="allocatedMw"/> is <see cref="double.NaN"/>,
    /// infinite, or negative.
    /// </exception>
    public PowerDistributionEntry(string name, double requiredMw, double allocatedMw)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ThrowIfNotFinite(requiredMw, nameof(requiredMw));
        ArgumentOutOfRangeException.ThrowIfNegative(requiredMw);
        ThrowIfNotFinite(allocatedMw, nameof(allocatedMw));
        ArgumentOutOfRangeException.ThrowIfNegative(allocatedMw);

        Name = name;
        RequiredMw = requiredMw;
        AllocatedMw = allocatedMw;
    }

    /// <summary>
    /// Gets the display name of the leaf consumer.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the power demanded by the leaf consumer in megawatts.
    /// </summary>
    public double RequiredMw { get; }

    /// <summary>
    /// Gets the power allocated to the leaf consumer in megawatts.
    /// </summary>
    public double AllocatedMw { get; }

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