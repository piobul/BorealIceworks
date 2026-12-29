namespace BorealIceworks.Core.Simulation;

/// <summary>
/// Provides the current simulation timestamp in seconds (D23).
/// </summary>
public interface ISimulationClock
{
    /// <summary>
    /// Gets the current simulation time in seconds.
    /// </summary>
    double SimTimeSeconds { get; }
}