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

    /// <summary>
    /// Default specific thermal power for uranium fuel per kilogram of fissile material, in megawatts per kilogram (D21).
    /// </summary>
    public const double UraniumSpecificPowerMwPerKg = 4.0;

    /// <summary>
    /// Default initial waste activity generated per kilogram of consumed uranium fuel, in becquerels per kilogram (D21).
    /// </summary>
    public const double UraniumWasteActivityBqPerKg = 1.0e13;

    /// <summary>
    /// Default radioactive half-life of spent uranium fuel waste, in simulation seconds (D21).
    /// </summary>
    public const double UraniumWasteHalfLifeSeconds = 9.5e8;

    /// <summary>
    /// Default thermal energy released per kilogram of consumed uranium fuel, in megajoules per kilogram (D22).
    /// </summary>
    public const double UraniumEnergyMjPerKg = 1.0e6;

    /// <summary>
    /// Default xenon poisoning buildup multiplier for uranium fuel (D22).
    /// </summary>
    public const double UraniumXenonBuildupFactor = 1.0;

    /// <summary>
    /// Default specific thermal power for MOX fuel per kilogram of fissile material, in megawatts per kilogram (D21).
    /// </summary>
    public const double MoxSpecificPowerMwPerKg = 4.0;

    /// <summary>
    /// Default initial waste activity generated per kilogram of consumed MOX fuel, in becquerels per kilogram (D21).
    /// </summary>
    public const double MoxWasteActivityBqPerKg = 3.0e13;

    /// <summary>
    /// Default radioactive half-life of spent MOX fuel waste, in simulation seconds (D21).
    /// </summary>
    public const double MoxWasteHalfLifeSeconds = 1.5e9;

    /// <summary>
    /// Default thermal energy released per kilogram of consumed MOX fuel, in megajoules per kilogram (D22).
    /// </summary>
    public const double MoxEnergyMjPerKg = 1.0e6;

    /// <summary>
    /// Default xenon poisoning buildup multiplier for MOX fuel (D22).
    /// </summary>
    public const double MoxXenonBuildupFactor = 1.3;

    /// <summary>
    /// Default neutron moderation efficiency for light water moderators in the interval (0, 1] (D22).
    /// </summary>
    public const double ModeratorLightWaterEfficiency = 1.0;

    /// <summary>
    /// Default neutron moderation efficiency for heavy water moderators in the interval (0, 1] (D22).
    /// </summary>
    public const double ModeratorHeavyWaterEfficiency = 0.95;

    /// <summary>
    /// Default neutron moderation efficiency for graphite moderators in the interval (0, 1] (D22).
    /// </summary>
    public const double ModeratorGraphiteEfficiency = 0.9;

    /// <summary>
    /// Default thermal heat capacity for a fuel rod, in megajoules per degree Celsius (D22).
    /// </summary>
    public const double FuelRodHeatCapacityMjPerC = 5.0;

    /// <summary>
    /// Default initial temperature for a fuel rod, in degrees Celsius (D22).
    /// </summary>
    public const double FuelRodInitialTemperatureC = 20.0;

    /// <summary>
    /// Default minimum temperature bound for a fuel rod, in degrees Celsius (D22).
    /// </summary>
    public const double FuelRodMinTemperatureC = -50.0;

    /// <summary>
    /// Default maximum temperature bound for a fuel rod, in degrees Celsius (D22).
    /// </summary>
    public const double FuelRodMaxTemperatureC = 3000.0;

    /// <summary>
    /// Default iodine-135 decay time constant in simulation seconds (D22).
    /// </summary>
    public const double ReactorCoreIodineTauSeconds = 3600.0;

    /// <summary>
    /// Default xenon-135 decay time constant in simulation seconds (D22).
    /// </summary>
    public const double ReactorCoreXenonTauSeconds = 5400.0;

    /// <summary>
    /// Default normalized xenon source coefficient from iodine decay in [0, 1] (D22).
    /// </summary>
    public const double ReactorCoreXenonSourceRatio = 0.5;

    /// <summary>
    /// Default baseline xenon removal ratio at zero power in (0, 1] (D22).
    /// </summary>
    public const double ReactorCoreXenonBurnoffBaseRatio = 0.3;

    /// <summary>
    /// Default maximum fractional thermal power reduction at full xenon poisoning in [0, 1] (D22).
    /// </summary>
    public const double ReactorCoreXenonMaxPowerPenalty = 0.6;

    /// <summary>
    /// Default remaining fuel mass fraction threshold at or below which a fuel rod is spent, in [0, 1] (D22).
    /// </summary>
    public const double ReactorCoreSpentFuelRatio = 0.05;

    /// <summary>
    /// Default core temperature threshold in degrees Celsius at or above which the control room requests overheating alert (D25).
    /// </summary>
    public const double ControlRoomOverheatEntryTemperatureC = 400.0;

    /// <summary>
    /// Default secondary loop temperature threshold in degrees Celsius below which the control room requests frozen loop state (D25).
    /// </summary>
    public const double ControlRoomFrozenEntryTemperatureC = 0.0;
}