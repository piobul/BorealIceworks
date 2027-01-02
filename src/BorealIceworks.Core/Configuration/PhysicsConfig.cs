using BorealIceworks.Core.Cooling;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Power;
using BorealIceworks.Core.Reactors;

namespace BorealIceworks.Core.Configuration;

/// <summary>
/// Immutable, validated physics and simulation configuration loaded from <c>data/physics.json</c> (D7, D8, D20, D21, D22, D25, D26, D27, D28).
/// </summary>
public sealed record PhysicsConfig
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="PhysicsConfig"/> record.
    /// </summary>
    /// <param name="fixedStepSeconds">The fixed simulation step duration in simulation seconds (D1).</param>
    /// <param name="maxStepsPerUpdate">The maximum number of fixed simulation steps executed per update tick.</param>
    /// <param name="gameSecondsPerRealSecond">The ratio of in-game seconds elapsed per real second.</param>
    /// <param name="scramRecoveryTemperatureC">The core temperature threshold in degrees Celsius required to recover from SCRAM.</param>
    /// <param name="startupPowerThresholdMw">The thermal power threshold in megawatts required for startup (D20).</param>
    /// <param name="shutdownPowerThresholdMw">The thermal power threshold in megawatts triggering shutdown (D20).</param>
    /// <param name="overheatClearTemperatureC">The core temperature threshold in degrees Celsius below which an overheat condition clears.</param>
    /// <param name="frozenThawTemperatureC">The secondary loop temperature threshold in degrees Celsius above which a frozen loop thaws (D20).</param>
    /// <param name="meltdownTemperatureC">The core temperature threshold in degrees Celsius initiating meltdown progression.</param>
    /// <param name="meltdownDurationSeconds">The duration in simulation seconds above meltdown temperature before meltdown occurs (D8).</param>
    /// <param name="uraniumFuel">The physical properties for uranium fuel (D11, D21, D22).</param>
    /// <param name="moxFuel">The physical properties for MOX fuel (D11, D21, D22).</param>
    /// <param name="moderator">The neutron moderation efficiencies by moderator type (D22).</param>
    /// <param name="fuelRod">The thermal properties and temperature bounds for fuel rods (D22).</param>
    /// <param name="reactorCore">The iodine-xenon kinetics and spent rod unloading properties for the reactor core (D22).</param>
    /// <param name="controlRoom">The control room entry temperature thresholds for overheat and frozen-loop requests (D25).</param>
    /// <param name="cooling">The physical parameters for cooling and safety loops (D26).</param>
    /// <param name="powerConversion">The physical parameters for steam condensation, turbine, and generator conversion (D27).</param>
    /// <param name="powerGrid">The electrical parameters for propulsion and radar power grid consumers (D28).</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any floating-point value is <see cref="double.NaN"/> or infinite;
    /// when <paramref name="fixedStepSeconds"/>, <paramref name="gameSecondsPerRealSecond"/>, or <paramref name="meltdownDurationSeconds"/> is less than or equal to zero;
    /// when <paramref name="maxStepsPerUpdate"/> is less than 1;
    /// or when <paramref name="shutdownPowerThresholdMw"/> is negative.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="uraniumFuel"/>, <paramref name="moxFuel"/>, <paramref name="moderator"/>,
    /// <paramref name="fuelRod"/>, <paramref name="reactorCore"/>, <paramref name="controlRoom"/>, <paramref name="cooling"/>,
    /// <paramref name="powerConversion"/>, or <paramref name="powerGrid"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="startupPowerThresholdMw"/> is not greater than <paramref name="shutdownPowerThresholdMw"/> (D20),
    /// when temperatures do not satisfy <paramref name="scramRecoveryTemperatureC"/> &lt; <paramref name="overheatClearTemperatureC"/> &lt; <paramref name="meltdownTemperatureC"/>,
    /// or when control room thresholds do not satisfy <c>OverheatClearTemperatureC &lt; OverheatEntryTemperatureC &lt; MeltdownTemperatureC</c> or <c>FrozenEntryTemperatureC &lt; FrozenThawTemperatureC</c> (D25).
    /// </exception>
    public PhysicsConfig(
        double fixedStepSeconds,
        int maxStepsPerUpdate,
        double gameSecondsPerRealSecond,
        double scramRecoveryTemperatureC,
        double startupPowerThresholdMw,
        double shutdownPowerThresholdMw,
        double overheatClearTemperatureC,
        double frozenThawTemperatureC,
        double meltdownTemperatureC,
        double meltdownDurationSeconds,
        FuelProperties uraniumFuel,
        FuelProperties moxFuel,
        ModeratorProperties moderator,
        FuelRodProperties fuelRod,
        ReactorCoreProperties reactorCore,
        ControlRoomProperties controlRoom,
        CoolingProperties cooling,
        PowerConversionProperties powerConversion,
        PowerGridProperties powerGrid)
    {
        ThrowIfNotFinite(fixedStepSeconds, nameof(fixedStepSeconds));
        ThrowIfNotFinite(gameSecondsPerRealSecond, nameof(gameSecondsPerRealSecond));
        ThrowIfNotFinite(scramRecoveryTemperatureC, nameof(scramRecoveryTemperatureC));
        ThrowIfNotFinite(startupPowerThresholdMw, nameof(startupPowerThresholdMw));
        ThrowIfNotFinite(shutdownPowerThresholdMw, nameof(shutdownPowerThresholdMw));
        ThrowIfNotFinite(overheatClearTemperatureC, nameof(overheatClearTemperatureC));
        ThrowIfNotFinite(frozenThawTemperatureC, nameof(frozenThawTemperatureC));
        ThrowIfNotFinite(meltdownTemperatureC, nameof(meltdownTemperatureC));
        ThrowIfNotFinite(meltdownDurationSeconds, nameof(meltdownDurationSeconds));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fixedStepSeconds);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStepsPerUpdate, 1);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gameSecondsPerRealSecond);
        ArgumentOutOfRangeException.ThrowIfNegative(shutdownPowerThresholdMw);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(meltdownDurationSeconds);

        if (startupPowerThresholdMw <= shutdownPowerThresholdMw)
        {
            throw new ArgumentException(
                "StartupPowerThresholdMw must be greater than ShutdownPowerThresholdMw (D20).",
                nameof(startupPowerThresholdMw));
        }

        if (scramRecoveryTemperatureC >= overheatClearTemperatureC ||
            overheatClearTemperatureC >= meltdownTemperatureC)
        {
            throw new ArgumentException(
                "Temperature thresholds must satisfy ScramRecoveryTemperatureC < OverheatClearTemperatureC < MeltdownTemperatureC.",
                nameof(scramRecoveryTemperatureC));
        }

        ArgumentNullException.ThrowIfNull(uraniumFuel);
        ArgumentNullException.ThrowIfNull(moxFuel);
        ArgumentNullException.ThrowIfNull(moderator);
        ArgumentNullException.ThrowIfNull(fuelRod);
        ArgumentNullException.ThrowIfNull(reactorCore);
        ArgumentNullException.ThrowIfNull(controlRoom);
        ArgumentNullException.ThrowIfNull(cooling);
        ArgumentNullException.ThrowIfNull(powerConversion);
        ArgumentNullException.ThrowIfNull(powerGrid);

        if (controlRoom.OverheatEntryTemperatureC <= overheatClearTemperatureC ||
            controlRoom.OverheatEntryTemperatureC >= meltdownTemperatureC)
        {
            throw new ArgumentException(
                "Control room overheat entry temperature must satisfy OverheatClearTemperatureC < OverheatEntryTemperatureC < MeltdownTemperatureC (D25).",
                nameof(controlRoom));
        }

        if (controlRoom.FrozenEntryTemperatureC >= frozenThawTemperatureC)
        {
            throw new ArgumentException(
                "Control room frozen entry temperature must satisfy FrozenEntryTemperatureC < FrozenThawTemperatureC (D25).",
                nameof(controlRoom));
        }

        FixedStepSeconds = fixedStepSeconds;
        MaxStepsPerUpdate = maxStepsPerUpdate;
        GameSecondsPerRealSecond = gameSecondsPerRealSecond;
        ScramRecoveryTemperatureC = scramRecoveryTemperatureC;
        StartupPowerThresholdMw = startupPowerThresholdMw;
        ShutdownPowerThresholdMw = shutdownPowerThresholdMw;
        OverheatClearTemperatureC = overheatClearTemperatureC;
        FrozenThawTemperatureC = frozenThawTemperatureC;
        MeltdownTemperatureC = meltdownTemperatureC;
        MeltdownDurationSeconds = meltdownDurationSeconds;
        UraniumFuel = uraniumFuel;
        MoxFuel = moxFuel;
        Moderator = moderator;
        FuelRod = fuelRod;
        ReactorCore = reactorCore;
        ControlRoom = controlRoom;
        Cooling = cooling;
        PowerConversion = powerConversion;
        PowerGrid = powerGrid;
    }

    /// <summary>
    /// Gets the default configuration built from <see cref="PhysicsConstants"/>.
    /// </summary>
    public static PhysicsConfig Default { get; } = new(
        PhysicsConstants.FixedStepSeconds,
        PhysicsConstants.MaxStepsPerUpdate,
        PhysicsConstants.GameSecondsPerRealSecond,
        PhysicsConstants.ScramRecoveryTemperatureC,
        PhysicsConstants.StartupPowerThresholdMw,
        PhysicsConstants.ShutdownPowerThresholdMw,
        PhysicsConstants.OverheatClearTemperatureC,
        PhysicsConstants.FrozenThawTemperatureC,
        PhysicsConstants.MeltdownTemperatureC,
        PhysicsConstants.MeltdownDurationSeconds,
        new FuelProperties(
            PhysicsConstants.UraniumSpecificPowerMwPerKg,
            PhysicsConstants.UraniumWasteActivityBqPerKg,
            PhysicsConstants.UraniumWasteHalfLifeSeconds,
            PhysicsConstants.UraniumEnergyMjPerKg,
            PhysicsConstants.UraniumXenonBuildupFactor),
        new FuelProperties(
            PhysicsConstants.MoxSpecificPowerMwPerKg,
            PhysicsConstants.MoxWasteActivityBqPerKg,
            PhysicsConstants.MoxWasteHalfLifeSeconds,
            PhysicsConstants.MoxEnergyMjPerKg,
            PhysicsConstants.MoxXenonBuildupFactor),
        new ModeratorProperties(
            PhysicsConstants.ModeratorLightWaterEfficiency,
            PhysicsConstants.ModeratorHeavyWaterEfficiency,
            PhysicsConstants.ModeratorGraphiteEfficiency),
        new FuelRodProperties(
            PhysicsConstants.FuelRodHeatCapacityMjPerC,
            PhysicsConstants.FuelRodInitialTemperatureC,
            PhysicsConstants.FuelRodMinTemperatureC,
            PhysicsConstants.FuelRodMaxTemperatureC),
        new ReactorCoreProperties(
            PhysicsConstants.ReactorCoreIodineTauSeconds,
            PhysicsConstants.ReactorCoreXenonTauSeconds,
            PhysicsConstants.ReactorCoreXenonSourceRatio,
            PhysicsConstants.ReactorCoreXenonBurnoffBaseRatio,
            PhysicsConstants.ReactorCoreXenonMaxPowerPenalty,
            PhysicsConstants.ReactorCoreSpentFuelRatio),
        new ControlRoomProperties(
            PhysicsConstants.ControlRoomOverheatEntryTemperatureC,
            PhysicsConstants.ControlRoomFrozenEntryTemperatureC),
        new CoolingProperties(
            PhysicsConstants.PrimaryHeatTransferMwPerC,
            PhysicsConstants.PrimaryHeatCapacityMjPerC,
            PhysicsConstants.PrimaryInitialTemperatureC,
            PhysicsConstants.SteamGeneratorHeatTransferMwPerC,
            PhysicsConstants.SecondaryHeatCapacityMjPerC,
            PhysicsConstants.SecondaryInitialTemperatureC,
            PhysicsConstants.SecondaryAmbientLossMwPerC,
            PhysicsConstants.SecondaryFreezeTemperatureC,
            PhysicsConstants.SecondaryThawTemperatureC,
            PhysicsConstants.SteamMassFlowKgPerSecPerC,
            PhysicsConstants.SteamBoilingTemperatureC,
            PhysicsConstants.AntiFreezeHeaterPowerMw,
            PhysicsConstants.AntiFreezeHeaterPriority,
            PhysicsConstants.EccsMaxCoolingPowerMw,
            PhysicsConstants.EccsInitialWaterReserveKg,
            PhysicsConstants.EccsLatentHeatMjPerKg,
            PhysicsConstants.CoolingMinTemperatureC,
            PhysicsConstants.CoolingMaxTemperatureC),
        new PowerConversionProperties(
            PhysicsConstants.SteamLatentHeatMjPerKg,
            PhysicsConstants.CondenserCoolingWaterTemperatureC,
            PhysicsConstants.TurbineEfficiencyRatio,
            PhysicsConstants.TurbineMaxRpm,
            PhysicsConstants.TurbineRatedPowerMw,
            PhysicsConstants.GeneratorEfficiencyRatio),
        new PowerGridProperties(
            PhysicsConstants.PropulsionMotorPriority,
            PhysicsConstants.PropulsionMotorDefaultDemandMw,
            PhysicsConstants.RadarPriority,
            PhysicsConstants.RadarBasePowerMw,
            PhysicsConstants.RadarActiveScanPowerMw));

    /// <summary>
    /// Gets the fixed simulation step duration in simulation seconds (D1).
    /// </summary>
    public double FixedStepSeconds { get; }

    /// <summary>
    /// Gets the maximum number of fixed simulation steps executed per update tick.
    /// </summary>
    public int MaxStepsPerUpdate { get; }

    /// <summary>
    /// Gets the ratio of in-game seconds elapsed per real second.
    /// </summary>
    public double GameSecondsPerRealSecond { get; }

    /// <summary>
    /// Gets the core temperature threshold in degrees Celsius required to recover from SCRAM.
    /// </summary>
    public double ScramRecoveryTemperatureC { get; }

    /// <summary>
    /// Gets the thermal power threshold in megawatts required for startup (D20).
    /// </summary>
    public double StartupPowerThresholdMw { get; }

    /// <summary>
    /// Gets the thermal power threshold in megawatts triggering shutdown (D20).
    /// </summary>
    public double ShutdownPowerThresholdMw { get; }

    /// <summary>
    /// Gets the core temperature threshold in degrees Celsius below which an overheat condition clears.
    /// </summary>
    public double OverheatClearTemperatureC { get; }

    /// <summary>
    /// Gets the secondary loop temperature threshold in degrees Celsius above which a frozen loop thaws (D20).
    /// </summary>
    public double FrozenThawTemperatureC { get; }

    /// <summary>
    /// Gets the core temperature threshold in degrees Celsius initiating meltdown progression.
    /// </summary>
    public double MeltdownTemperatureC { get; }

    /// <summary>
    /// Gets the duration in simulation seconds above meltdown temperature before meltdown occurs (D8).
    /// </summary>
    public double MeltdownDurationSeconds { get; }

    /// <summary>
    /// Gets the physical properties for uranium fuel (D11, D21, D22).
    /// </summary>
    public FuelProperties UraniumFuel { get; }

    /// <summary>
    /// Gets the physical properties for MOX fuel (D11, D21, D22).
    /// </summary>
    public FuelProperties MoxFuel { get; }

    /// <summary>
    /// Gets the neutron moderation efficiencies by moderator type (D22).
    /// </summary>
    public ModeratorProperties Moderator { get; }

    /// <summary>
    /// Gets the thermal properties and temperature bounds for fuel rods (D22).
    /// </summary>
    public FuelRodProperties FuelRod { get; }

    /// <summary>
    /// Gets the iodine-xenon kinetics and spent rod unloading properties for the reactor core (D22).
    /// </summary>
    public ReactorCoreProperties ReactorCore { get; }

    /// <summary>
    /// Gets the control room entry temperature thresholds for overheat and frozen-loop detection (D25).
    /// </summary>
    public ControlRoomProperties ControlRoom { get; }

    /// <summary>
    /// Gets the physical parameters for cooling and safety loops (D26).
    /// </summary>
    public CoolingProperties Cooling { get; }

    /// <summary>
    /// Gets the physical parameters for steam condensation, turbine, and generator conversion (D27).
    /// </summary>
    public PowerConversionProperties PowerConversion { get; }

    /// <summary>
    /// Gets the electrical parameters for propulsion and radar power grid consumers (D28).
    /// </summary>
    public PowerGridProperties PowerGrid { get; }

    private static void ThrowIfNotFinite(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"{paramName} must be a finite number.");
        }
    }
}