namespace BorealIceworks.Core.Configuration;

/// <summary>
/// Default fallback physics and simulation constants (D7).
/// </summary>
public static class PhysicsConstants
{
    /// <summary>
    /// Default fixed simulation step duration in simulation seconds (D1).
    /// </summary>
    public const double FixedStepSeconds = 1.0;

    /// <summary>
    /// Default maximum number of fixed simulation steps executed per update tick.
    /// </summary>
    public const int MaxStepsPerUpdate = 20;

    /// <summary>
    /// Default ratio of in-game seconds elapsed per real second.
    /// </summary>
    public const double GameSecondsPerRealSecond = 60.0;

    /// <summary>
    /// Default core temperature threshold in degrees Celsius required to recover from SCRAM.
    /// </summary>
    public const double ScramRecoveryTemperatureC = 100.0;

    /// <summary>
    /// Default thermal power threshold in megawatts required for startup (D20).
    /// </summary>
    public const double StartupPowerThresholdMw = 5.0;

    /// <summary>
    /// Default thermal power threshold in megawatts triggering shutdown (D20).
    /// </summary>
    public const double ShutdownPowerThresholdMw = 1.0;

    /// <summary>
    /// Default temperature threshold in degrees Celsius below which an overheat condition clears.
    /// </summary>
    public const double OverheatClearTemperatureC = 350.0;

    /// <summary>
    /// Default secondary loop temperature threshold in degrees Celsius above which a frozen loop thaws (D20).
    /// </summary>
    public const double FrozenThawTemperatureC = 5.0;

    /// <summary>
    /// Default core temperature threshold in degrees Celsius initiating meltdown progression.
    /// </summary>
    public const double MeltdownTemperatureC = 800.0;

    /// <summary>
    /// Default duration in simulation seconds above meltdown temperature before meltdown occurs (D8).
    /// </summary>
    public const double MeltdownDurationSeconds = 60.0;
}