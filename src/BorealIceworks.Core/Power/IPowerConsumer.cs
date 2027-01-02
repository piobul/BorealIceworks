namespace BorealIceworks.Core.Power;

/// <summary>
/// Component interface for the ship electrical grid Composite pattern (D9).
/// </summary>
public interface IPowerConsumer
{
    /// <summary>
    /// Gets the display identifier of this consumer.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the shedding priority of this consumer; higher values are preserved longer during shortages.
    /// </summary>
    int Priority { get; }

    /// <summary>
    /// Returns the electrical power currently required by this consumer in megawatts.
    /// </summary>
    /// <returns>The non-negative power demand in megawatts.</returns>
    double GetRequiredPowerMw();

    /// <summary>
    /// Allocates up to <paramref name="availableMw"/> megawatts to this consumer.
    /// </summary>
    /// <param name="availableMw">The electrical power offered in megawatts.</param>
    /// <returns>The actual electrical power allocated in megawatts.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="availableMw"/> is <see cref="double.NaN"/>, infinite, or negative.
    /// </exception>
    double AllocatePowerMw(double availableMw);

    /// <summary>
    /// Enumerates all leaf consumers contained under this node for leaf-level load shedding (D9).
    /// </summary>
    /// <returns>The sequence of leaf <see cref="IPowerConsumer"/> instances.</returns>
    IEnumerable<IPowerConsumer> GetLeaves();
}