namespace BorealIceworks.Core.Power;

/// <summary>
/// Composite node grouping electrical consumers while delegating load shedding to leaf priorities (D9, D28).
/// </summary>
public sealed class PowerSubsystemGroup : IPowerConsumer
{
    private readonly List<IPowerConsumer> _children = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="PowerSubsystemGroup"/> class.
    /// </summary>
    /// <param name="name">The display identifier of the subsystem group.</param>
    /// <param name="priority">The structural priority metadata (not used for leaf-level load shedding).</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="priority"/> is negative.</exception>
    public PowerSubsystemGroup(string name, int priority = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(priority);

        Name = name;
        Priority = priority;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public int Priority { get; }

    /// <summary>
    /// Adds a child consumer while preserving a strict acyclic tree with unique nodes and leaves.
    /// </summary>
    /// <param name="consumer">The consumer node to add.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="consumer"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when adding <paramref name="consumer"/> would reference this group, create a cycle,
    /// or introduce a duplicate node or leaf in the hierarchy.
    /// </exception>
    public void Add(IPowerConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);

        if (ReferenceEquals(consumer, this))
        {
            throw new ArgumentException("A power subsystem group cannot contain itself.", nameof(consumer));
        }

        if (ContainsNode(consumer, this))
        {
            throw new ArgumentException(
                "Adding this consumer would create a cycle in the power grid hierarchy.",
                nameof(consumer));
        }

        if (ContainsNode(this, consumer))
        {
            throw new ArgumentException(
                "The consumer is already present in this power subsystem group hierarchy.",
                nameof(consumer));
        }

        HashSet<IPowerConsumer> existingLeaves = new(GetLeaves(), ReferenceEqualityComparer.Instance);
        foreach (IPowerConsumer leaf in consumer.GetLeaves())
        {
            if (existingLeaves.Contains(leaf))
            {
                throw new ArgumentException(
                    $"Leaf consumer '{leaf.Name}' is already present in this power subsystem group hierarchy.",
                    nameof(consumer));
            }
        }

        _children.Add(consumer);
    }

    /// <summary>
    /// Removes a direct child consumer from this group if present.
    /// </summary>
    /// <param name="consumer">The direct child consumer to remove.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="consumer"/> is <see langword="null"/>.</exception>
    public void Remove(IPowerConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        _children.Remove(consumer);
    }

    /// <summary>
    /// Returns a read-only view of this group's direct children.
    /// </summary>
    /// <returns>A read-only list of direct child consumers.</returns>
    public IReadOnlyList<IPowerConsumer> GetChildren() => _children.AsReadOnly();

    /// <inheritdoc />
    public double GetRequiredPowerMw()
    {
        double total = 0.0;
        foreach (IPowerConsumer child in _children)
        {
            total += child.GetRequiredPowerMw();
        }

        return total;
    }

    /// <inheritdoc />
    public double AllocatePowerMw(double availableMw)
    {
        if (!double.IsFinite(availableMw))
        {
            throw new ArgumentOutOfRangeException(
                nameof(availableMw),
                availableMw,
                "availableMw must be a finite number.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(availableMw);

        IPowerConsumer[] leaves = GetLeaves().ToArray();
        var orderedLeaves = leaves
            .Select((leaf, index) => (Leaf: leaf, Index: index))
            .OrderByDescending(item => item.Leaf.Priority)
            .ThenBy(item => item.Index);

        double remainingMw = availableMw;
        double totalAllocatedMw = 0.0;

        foreach ((IPowerConsumer leaf, _) in orderedLeaves)
        {
            double allocatedMw = leaf.AllocatePowerMw(remainingMw);
            remainingMw = Math.Max(0.0, remainingMw - allocatedMw);
            totalAllocatedMw += allocatedMw;
        }

        return totalAllocatedMw;
    }

    /// <inheritdoc />
    public IEnumerable<IPowerConsumer> GetLeaves()
    {
        foreach (IPowerConsumer child in _children)
        {
            foreach (IPowerConsumer leaf in child.GetLeaves())
            {
                yield return leaf;
            }
        }
    }

    private static bool ContainsNode(IPowerConsumer node, IPowerConsumer target)
    {
        if (ReferenceEquals(node, target))
        {
            return true;
        }

        if (node is PowerSubsystemGroup group)
        {
            foreach (IPowerConsumer child in group._children)
            {
                if (ContainsNode(child, target))
                {
                    return true;
                }
            }
        }

        return false;
    }
}