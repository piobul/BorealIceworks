namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Canonical names for reactor operating states used in dictionaries and save/load (D20).
/// </summary>
public static class ReactorStateNames
{
    /// <summary>
    /// Cold shutdown state name.
    /// </summary>
    public const string ColdShutdown = "ColdShutdown";

    /// <summary>
    /// Normal operation state name.
    /// </summary>
    public const string NormalOperation = "NormalOperation";

    /// <summary>
    /// Overheating alert state name.
    /// </summary>
    public const string OverheatingAlert = "OverheatingAlert";

    /// <summary>
    /// Frozen secondary loop state name.
    /// </summary>
    public const string FrozenLoop = "FrozenLoop";

    /// <summary>
    /// SCRAM emergency state name.
    /// </summary>
    public const string ScramEmergency = "ScramEmergency";
}