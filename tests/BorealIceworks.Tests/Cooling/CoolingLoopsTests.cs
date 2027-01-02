using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Cooling;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Reactors;
using Xunit;

namespace BorealIceworks.Tests.Cooling;

public sealed class CoolingLoopsTests
{
    private static ReactorCore CreateCoreWithTemperature(double temperatureC)
    {
        PhysicsConfig config = PhysicsConfig.Default;
        var rodProps = new FuelRodProperties(
            config.FuelRod.HeatCapacityMjPerC,
            temperatureC,
            config.FuelRod.MinTemperatureC,
            config.FuelRod.MaxTemperatureC);
        var fuel = new UraniumFuel(10.0, 0.05, "LEU", config.UraniumFuel);
        var fuelRod = new FuelRod(fuel, rodProps);
        var controlRod = new ControlRod();
        controlRod.Insert(1.0);
        var moderator = new Moderator(ModeratorType.LightWater, config.Moderator.GetEfficiencies());
        return new ReactorCore([fuelRod], [controlRod], moderator, config.ReactorCore);
    }

    [Theory]
    [InlineData(-0.5, 0.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(0.6, 0.6)]
    [InlineData(1.0, 1.0)]
    [InlineData(1.5, 1.0)]
    public void Pump_SetFlowRate_ClampsToUnitInterval(double input, double expected)
    {
        // Arrange
        var pump = new Pump();

        // Act
        pump.SetFlowRate(input);

        // Assert
        Assert.Equal(expected, pump.FlowRateRatio);
        Assert.Equal(expected, pump.EffectiveFlowRatio);
    }

    [Fact]
    public void PrimaryLoop_ZeroFlow_RemovesNoHeatAndLeavesCoreUnchanged()
    {
        // Arrange
        CoolingProperties props = PhysicsConfig.Default.Cooling;
        var pumps = new[] { new Pump(0.0), new Pump(0.0) };
        var primary = new PrimaryLoop(pumps, props);
        ReactorCore core = CreateCoreWithTemperature(320.0);

        // Act
        double removedMw = primary.RemoveHeat(core, 200.0, 1.0);

        // Assert
        Assert.Equal(0.0, removedMw);
        Assert.Equal(20.0, primary.CoolantTemperatureC);
        Assert.Equal(320.0, core.CoreTemperatureC);
    }

    [Fact]
    public void PrimaryLoop_RemoveHeat_DoesNotCoolCoreAndHeatsCoolant()
    {
        // Arrange
        CoolingProperties props = PhysicsConfig.Default.Cooling;
        var primary = new PrimaryLoop([new Pump(1.0), new Pump(1.0)], props);
        ReactorCore core = CreateCoreWithTemperature(120.0);

        // Act
        double removedMw = primary.RemoveHeat(core, 500.0, 2.0);

        // Assert
        Assert.Equal(300.0, removedMw, 6);
        Assert.Equal(120.0, core.CoreTemperatureC);
        Assert.Equal(21.2, primary.CoolantTemperatureC, 6);
    }

    [Fact]
    public void SteamGenerator_TransferHeatMw_PreservesEnergyBalance()
    {
        // Arrange
        CoolingProperties props = PhysicsConfig.Default.Cooling;
        var primary = new PrimaryLoop([new Pump(1.0), new Pump(1.0)], props);
        ReactorCore core = CreateCoreWithTemperature(500.0);
        primary.RemoveHeat(core, 10000.0, 10.0);
        var secondary = new SecondaryLoop(props);
        var steamGenerator = new SteamGenerator(secondary, props);

        double initialEnergyMj = primary.CoolantTemperatureC * props.PrimaryHeatCapacityMjPerC
            + secondary.TemperatureC * props.SecondaryHeatCapacityMjPerC;

        // Act
        double transferredMw = steamGenerator.TransferHeatMw(primary, 2.0);

        // Assert
        double finalEnergyMj = primary.CoolantTemperatureC * props.PrimaryHeatCapacityMjPerC
            + secondary.TemperatureC * props.SecondaryHeatCapacityMjPerC;
        Assert.True(transferredMw > 0.0);
        Assert.Equal(initialEnergyMj, finalEnergyMj, 6);
    }

    [Fact]
    public void SecondaryLoop_FreezeAndThaw_RespectsHysteresis()
    {
        // Arrange
        CoolingProperties props = PhysicsConfig.Default.Cooling;
        var loop = new SecondaryLoop(props);

        // Act & Assert: cool below 0 -> frozen
        loop.RemoveHeat(6300.0, 1.0); // 20 - 21 = -1 C
        Assert.True(loop.IsFrozen);
        Assert.Equal(0.0, loop.GetSteamMassFlowKgPerSec());

        // Warm to 4 C (still <= 5) -> stays frozen
        loop.AddHeat(1500.0, 1.0); // -1 + 5 = 4 C
        Assert.True(loop.IsFrozen);

        // Warm to 6 C (> 5) -> thaws
        loop.AddHeat(600.0, 1.0); // 4 + 2 = 6 C
        Assert.False(loop.IsFrozen);
    }

    [Fact]
    public void EmergencyCoolingSystem_WaterDepletion_PreventsReactivation()
    {
        // Arrange
        CoolingProperties props = PhysicsConfig.Default.Cooling;
        var eccs = new EmergencyCoolingSystem([new Pump(), new Pump()], props);
        ReactorCore core = CreateCoreWithTemperature(500.0);

        // Act
        bool activated = eccs.Activate(core);
        double removedMw = eccs.RemoveHeat(core, 100.0, 2000.0); // Reserve supports 50000 * 2.26 / 2000 = 56.5 MW
        bool reactivated = eccs.Activate(core);

        // Assert
        Assert.True(activated);
        Assert.Equal(56.5, removedMw, 6);
        Assert.Equal(0.0, eccs.WaterReserveKg, 6);
        Assert.False(eccs.IsActive);
        Assert.False(reactivated);
        Assert.Equal(500.0, core.CoreTemperatureC);
    }

    [Fact]
    public void AntiFreezeHeater_WarmPipelines_ScalesProportionallyToAllocatedPower()
    {
        // Arrange
        CoolingProperties props = PhysicsConfig.Default.Cooling;
        var heater = new AntiFreezeHeater("Pipe Heater", props);
        var loop = new SecondaryLoop(props);
        heater.SetEnabled(true);

        // Act
        double allocatedMw = heater.AllocatePowerMw(2.5);
        heater.WarmPipelines(loop, 60.0); // 2.5 MW * 60 s / 300 MJ/C = +0.5 C

        // Assert
        Assert.Equal(2.5, allocatedMw, 6);
        Assert.Equal(20.5, loop.TemperatureC, 6);
        Assert.Equal(3, heater.Priority);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void CoolingLoops_NonPositiveDt_ReturnsZeroAndHasNoEffect(double dt)
    {
        // Arrange
        CoolingProperties props = PhysicsConfig.Default.Cooling;
        var primary = new PrimaryLoop([new Pump(), new Pump()], props);
        var secondary = new SecondaryLoop(props);
        var steamGenerator = new SteamGenerator(secondary, props);
        var eccs = new EmergencyCoolingSystem([new Pump(), new Pump()], props);
        ReactorCore core = CreateCoreWithTemperature(300.0);
        eccs.Activate(core);

        // Act
        double primaryRemoved = primary.RemoveHeat(core, 100.0, dt);
        double sgTransferred = steamGenerator.TransferHeatMw(primary, dt);
        double eccsRemoved = eccs.RemoveHeat(core, 100.0, dt);

        // Assert
        Assert.Equal(0.0, primaryRemoved);
        Assert.Equal(0.0, sgTransferred);
        Assert.Equal(0.0, eccsRemoved);
        Assert.Equal(20.0, primary.CoolantTemperatureC);
        Assert.Equal(20.0, secondary.TemperatureC);
        Assert.Equal(props.EccsInitialWaterReserveKg, eccs.WaterReserveKg);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-1.0)]
    public void CoolingLoops_InvalidPower_ThrowsArgumentOutOfRangeException(double invalidMw)
    {
        // Arrange
        CoolingProperties props = PhysicsConfig.Default.Cooling;
        var primary = new PrimaryLoop([new Pump(), new Pump()], props);
        var secondary = new SecondaryLoop(props);
        var heater = new AntiFreezeHeater("Pipe Heater", props);
        var eccs = new EmergencyCoolingSystem([new Pump(), new Pump()], props);
        ReactorCore core = CreateCoreWithTemperature(300.0);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => primary.RemoveHeat(core, invalidMw, 1.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => primary.ReleaseHeat(invalidMw, 1.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => secondary.AddHeat(invalidMw, 1.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => secondary.RemoveHeat(invalidMw, 1.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => heater.AllocatePowerMw(invalidMw));
        Assert.Throws<ArgumentOutOfRangeException>(() => eccs.RemoveHeat(core, invalidMw, 1.0));
    }
}