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

    /// <summary>
    /// Default primary loop heat transfer coefficient in megawatts per degree Celsius (D26).
    /// </summary>
    public const double PrimaryHeatTransferMwPerC = 3.0;

    /// <summary>
    /// Default primary loop coolant heat capacity in megajoules per degree Celsius (D26).
    /// </summary>
    public const double PrimaryHeatCapacityMjPerC = 500.0;

    /// <summary>
    /// Default initial primary loop coolant temperature in degrees Celsius (D26).
    /// </summary>
    public const double PrimaryInitialTemperatureC = 20.0;

    /// <summary>
    /// Default steam generator heat transfer coefficient in megawatts per degree Celsius (D26).
    /// </summary>
    public const double SteamGeneratorHeatTransferMwPerC = 3.0;

    /// <summary>
    /// Default secondary loop heat capacity in megajoules per degree Celsius (D26).
    /// </summary>
    public const double SecondaryHeatCapacityMjPerC = 300.0;

    /// <summary>
    /// Default initial secondary loop temperature in degrees Celsius (D26).
    /// </summary>
    public const double SecondaryInitialTemperatureC = 20.0;

    /// <summary>
    /// Default secondary loop ambient heat loss coefficient in megawatts per degree Celsius (D26).
    /// </summary>
    public const double SecondaryAmbientLossMwPerC = 0.05;

    /// <summary>
    /// Default temperature below which the secondary loop freezes in degrees Celsius (D26).
    /// </summary>
    public const double SecondaryFreezeTemperatureC = 0.0;

    /// <summary>
    /// Default temperature above which a frozen secondary loop thaws in degrees Celsius (D26).
    /// </summary>
    public const double SecondaryThawTemperatureC = 5.0;

    /// <summary>
    /// Default steam mass flow generation coefficient per degree above boiling in kg/s/°C (D26).
    /// </summary>
    public const double SteamMassFlowKgPerSecPerC = 0.3;

    /// <summary>
    /// Default boiling threshold temperature for steam generation in degrees Celsius (D26).
    /// </summary>
    public const double SteamBoilingTemperatureC = 100.0;

    /// <summary>
    /// Default anti-freeze heater nominal power draw and heating in megawatts (D26).
    /// </summary>
    public const double AntiFreezeHeaterPowerMw = 5.0;

    /// <summary>
    /// Default anti-freeze heater load-shedding priority (D26).
    /// </summary>
    public const int AntiFreezeHeaterPriority = 3;

    /// <summary>
    /// Default maximum ECCS cooling power in megawatts (D26).
    /// </summary>
    public const double EccsMaxCoolingPowerMw = 100.0;

    /// <summary>
    /// Default initial ECCS water reserve in kilograms (D26).
    /// </summary>
    public const double EccsInitialWaterReserveKg = 50000.0;

    /// <summary>
    /// Default latent heat of vaporization for ECCS water consumption in MJ/kg (D26).
    /// </summary>
    public const double EccsLatentHeatMjPerKg = 2.26;

    /// <summary>
    /// Default minimum temperature bound for cooling loops in degrees Celsius (D26).
    /// </summary>
    public const double CoolingMinTemperatureC = -50.0;

    /// <summary>
    /// Default maximum temperature bound for cooling loops in degrees Celsius (D26).
    /// </summary>
    public const double CoolingMaxTemperatureC = 1000.0;

    /// <summary>
    /// Default latent heat of vaporization for steam condensation in the condenser, in MJ/kg (D27).
    /// </summary>
    public const double SteamLatentHeatMjPerKg = 2.26;

    /// <summary>
    /// Default condenser cooling water temperature in degrees Celsius (D27).
    /// </summary>
    public const double CondenserCoolingWaterTemperatureC = 2.0;

    /// <summary>
    /// Default turbine efficiency factor applied to Carnot efficiency in (0, 1] (D27).
    /// </summary>
    public const double TurbineEfficiencyRatio = 0.85;

    /// <summary>
    /// Default maximum turbine rotational speed in revolutions per minute (D27).
    /// </summary>
    public const double TurbineMaxRpm = 3000.0;

    /// <summary>
    /// Default rated turbine mechanical power corresponding to maximum RPM, in MW (D27).
    /// </summary>
    public const double TurbineRatedPowerMw = 60.0;

    /// <summary>
    /// Default generator electrical conversion efficiency in (0, 1] (D27).
    /// </summary>
    public const double GeneratorEfficiencyRatio = 0.98;

    /// <summary>
    /// Default propulsion motor load-shedding priority (D28).
    /// </summary>
    public const int PropulsionMotorPriority = 2;

    /// <summary>
    /// Default propulsion motor electrical power demand in MW (D28).
    /// </summary>
    public const double PropulsionMotorDefaultDemandMw = 0.0;

    /// <summary>
    /// Default radar system load-shedding priority (D28).
    /// </summary>
    public const int RadarPriority = 1;

    /// <summary>
    /// Default passive radar electrical power demand in MW (D28).
    /// </summary>
    public const double RadarBasePowerMw = 1.0;

    /// <summary>
    /// Default active-scan radar electrical power demand in MW (D28).
    /// </summary>
    public const double RadarActiveScanPowerMw = 4.0;
}