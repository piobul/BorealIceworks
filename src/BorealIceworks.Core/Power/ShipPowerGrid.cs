namespace BorealIceworks.Core.Power;

/// <summary>
/// Allocates available electrical power across leaf consumers by descending leaf priority (D9, D28).
/// </summary>
public sealed class ShipPowerGrid
{
    private readonly IPowerConsumer _rootConsumer;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShipPowerGrid"/> class.
    /// </summary>
    /// <param name="root">The root consumer node of the ship power hierarchy.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="root"/> is <see langword="null"/>.</exception>
    public ShipPowerGrid(IPowerConsumer root)
    {
        ArgumentNullException.ThrowIfNull(root);
        _rootConsumer = root;
    }

    /// <summary>
    /// Returns a read-only snapshot of all leaf consumers in tree traversal order.
    /// </summary>
    /// <returns>A read-only list of leaf <see cref="IPowerConsumer"/> instances.</returns>
    public IReadOnlyList<IPowerConsumer> GetConsumers() =>
        Array.AsReadOnly(_rootConsumer.GetLeaves().ToArray());

    /// <summary>
    /// Distributes <paramref name="availableMw"/> across all leaf consumers from highest to lowest leaf priority,
    /// breaking ties in tree order and invoking every leaf (including with 0 MW).
    /// </summary>
    /// <param name="availableMw">The non-negative finite electrical power supply in megawatts.</param>
    /// <returns>A <see cref="PowerDistribution"/> snapshot ordered by tree traversal order.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="availableMw"/> is <see cref="double.NaN"/>, infinite, or negative.
    /// </exception>
    public PowerDistribution AllocatePower(double availableMw)
    {
        if (!double.IsFinite(availableMw))
        {
            throw new ArgumentOutOfRangeException(
                nameof(availableMw),
                availableMw,
                "availableMw must be a finite number.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(availableMw);

        IPowerConsumer[] leaves = _rootConsumer.GetLeaves().ToArray();
        var entries = new PowerDistributionEntry[leaves.Length];
        var orderedLeaves = leaves
            .Select((leaf, index) => (Leaf: leaf, Index: index))
            .OrderByDescending(item => item.Leaf.Priority)
            .ThenBy(item => item.Index);

        double remainingMw = availableMw;
        foreach ((IPowerConsumer leaf, int index) in orderedLeaves)
        {
            double requiredMw = leaf.GetRequiredPowerMw();
            double allocatedMw = leaf.AllocatePowerMw(remainingMw);
            remainingMw = Math.Max(0.0, remainingMw - allocatedMw);
            entries[index] = new PowerDistributionEntry(leaf.Name, requiredMw, allocatedMw);
        }

        return new PowerDistribution(entries);
    }
}