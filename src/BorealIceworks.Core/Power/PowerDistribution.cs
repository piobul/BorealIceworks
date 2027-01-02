namespace BorealIceworks.Core.Power;

/// <summary>
/// Read-only snapshot of per-consumer electrical power allocations produced by <see cref="ShipPowerGrid"/> (D9, D13, D28).
/// </summary>
public sealed class PowerDistribution
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PowerDistribution"/> class.
    /// </summary>
    /// <param name="entries">The sequence of leaf allocation entries.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="entries"/> or any of its elements is <see langword="null"/>.
    /// </exception>
    public PowerDistribution(IReadOnlyList<PowerDistributionEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        PowerDistributionEntry[] copy = entries.ToArray();
        foreach (PowerDistributionEntry entry in copy)
        {
            ArgumentNullException.ThrowIfNull(entry, nameof(entries));
        }

        Entries = Array.AsReadOnly(copy);
    }

    /// <summary>
    /// Gets the read-only list of per-consumer power allocation entries in tree order.
    /// </summary>
    public IReadOnlyList<PowerDistributionEntry> Entries { get; }
}