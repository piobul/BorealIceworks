namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Identifies the neutron moderator material used by a reactor.
/// </summary>
public enum ModeratorType
{
    /// <summary>
    /// Light water (H2O) moderator.
    /// </summary>
    LightWater,

    /// <summary>
    /// Heavy water (D2O) moderator.
    /// </summary>
    HeavyWater,

    /// <summary>
    /// Graphite moderator.
    /// </summary>
    Graphite
}