using BorealIceworks.Core.Reactors;

namespace BorealIceworks.Core.Cooling;

/// <summary>
/// Represents an activatable reactor safety system (D26).
/// </summary>
public interface ISafetySystem
{
    /// <summary>
    /// Attempts to activate the safety system for the specified reactor core.
    /// </summary>
    /// <param name="core">The reactor core protected by this safety system.</param>
    /// <returns><see langword="true"/> if the system is active after the call; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="core"/> is <see langword="null"/>.
    /// </exception>
    bool Activate(ReactorCore core);

    /// <summary>
    /// Deactivates the safety system.
    /// </summary>
    void Deactivate();
}