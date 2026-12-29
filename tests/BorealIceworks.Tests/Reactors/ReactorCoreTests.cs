using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Reactors;
using Xunit;

namespace BorealIceworks.Tests.Reactors;

public sealed class ReactorCoreTests
{
    private static ReactorCoreProperties DefaultProperties => PhysicsConfig.Default.ReactorCore;

    private static Moderator CreateModerator(ModeratorType type = ModeratorType.LightWater) =>
        new(type, PhysicsConfig.Default.Moderator.GetEfficiencies());

    private static FuelRod CreateFuelRod(double massKg = 100.0, double enrichment = 0.2)
    {
        var fuel = new UraniumFuel(massKg, enrichment, "LEU", PhysicsConfig.Default.UraniumFuel);
        return new FuelRod(fuel, PhysicsConfig.Default.FuelRod);
    }

    private static ReactorCore CreateCore(
        IEnumerable<FuelRod>? fuelRods = null,
        IEnumerable<ControlRod>? controlRods = null,
        Moderator? moderator = null,
        ReactorCoreProperties? properties = null)
    {
        return new ReactorCore(
            fuelRods ?? [CreateFuelRod()],
            controlRods ?? [new ControlRod()],
            moderator ?? CreateModerator(),
            properties ?? DefaultProperties);
    }

    [Fact]
    public void GetTotalThermalPowerMw_RodsFullyInserted_ReturnsZero()
    {
        // Arrange
        ReactorCore core = CreateCore();
        core.AdjustControlRods(1.0);

        // Act
        double powerMw = core.GetTotalThermalPowerMw();

        // Assert
        Assert.Equal(0.0, powerMw);
    }

    [Fact]
    public void GetTotalThermalPowerMw_HigherXenon_ReducesPower()
    {
        // Arrange
        ReactorCore core = CreateCore();
        core.AdjustControlRods(0.0);
        double initialPowerMw = core.GetTotalThermalPowerMw();

        // Act
        for (int i = 0; i < 60; i++)
        {
            core.Tick(60.0);
        }

        double poisonedPowerMw = core.GetTotalThermalPowerMw();

        // Assert
        Assert.True(core.XenonRatio > 0.0);
        Assert.True(poisonedPowerMw < initialPowerMw);
    }

    [Fact]
    public void AdjustControlRods_OutOfRange_ClampsAllRods()
    {
        // Arrange
        ReactorCore core = CreateCore(controlRods: [new ControlRod(), new ControlRod()]);

        // Act
        core.AdjustControlRods(-0.5);

        // Assert
        Assert.All(core.ControlRods, rod => Assert.Equal(0.0, rod.InsertionRatio));

        // Act
        core.AdjustControlRods(1.5);

        // Assert
        Assert.All(core.ControlRods, rod => Assert.Equal(1.0, rod.InsertionRatio));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-5.0)]
    public void Tick_NonPositiveDt_ChangesNothing(double dt)
    {
        // Arrange
        ReactorCore core = CreateCore();
        core.AdjustControlRods(0.0);
        double initialTemp = core.CoreTemperatureC;
        double initialMass = core.FuelRods[0].Fuel.MassKg;
        double initialIodine = core.IodineRatio;
        double initialXenon = core.XenonRatio;

        // Act
        core.Tick(dt);

        // Assert
        Assert.Equal(initialTemp, core.CoreTemperatureC);
        Assert.Equal(initialMass, core.FuelRods[0].Fuel.MassKg);
        Assert.Equal(initialIodine, core.IodineRatio);
        Assert.Equal(initialXenon, core.XenonRatio);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Tick_NonFiniteDt_ThrowsAndKeepsState(double dt)
    {
        // Arrange
        ReactorCore core = CreateCore();
        core.AdjustControlRods(0.0);
        double initialTemp = core.CoreTemperatureC;
        double initialMass = core.FuelRods[0].Fuel.MassKg;
        double initialIodine = core.IodineRatio;
        double initialXenon = core.XenonRatio;

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => core.Tick(dt));
        Assert.Equal(initialTemp, core.CoreTemperatureC);
        Assert.Equal(initialMass, core.FuelRods[0].Fuel.MassKg);
        Assert.Equal(initialIodine, core.IodineRatio);
        Assert.Equal(initialXenon, core.XenonRatio);
    }

    [Fact]
    public void Tick_LongRun_XenonStaysWithinUnitInterval()
    {
        // Arrange
        ReactorCore core = CreateCore(fuelRods: [CreateFuelRod(massKg: 10000.0)]);
        core.AdjustControlRods(0.0);

        // Act
        for (int i = 0; i < 500; i++)
        {
            core.Tick(100.0);
        }

        // Assert
        Assert.InRange(core.IodineRatio, 0.0, 1.0);
        Assert.InRange(core.XenonRatio, 0.0, 1.0);
    }

    [Fact]
    public void Tick_AfterPowerDrop_XenonRisesBeforeFalling()
    {
        // Arrange
        ReactorCore core = CreateCore(fuelRods: [CreateFuelRod(massKg: 10000.0)]);
        core.AdjustControlRods(0.0);
        for (int i = 0; i < 200; i++)
        {
            core.Tick(60.0);
        }

        double xenonAtDrop = core.XenonRatio;

        // Act
        core.Scram();
        core.Tick(60.0);
        double xenonAfterDrop = core.XenonRatio;

        for (int i = 0; i < 500; i++)
        {
            core.Tick(60.0);
        }

        double xenonAfterDecay = core.XenonRatio;

        // Assert
        Assert.True(xenonAfterDrop > xenonAtDrop);
        Assert.True(xenonAfterDecay < xenonAfterDrop);
    }

    [Fact]
    public void Scram_InsertsAllControlRods()
    {
        // Arrange
        ReactorCore core = CreateCore(controlRods: [new ControlRod(), new ControlRod()]);
        core.AdjustControlRods(0.2);

        // Act
        core.Scram();

        // Assert
        Assert.All(core.ControlRods, rod => Assert.Equal(1.0, rod.InsertionRatio));
    }

    [Fact]
    public void UnloadSpentRods_RemovesOnlySpentRodsAndReturnsWaste()
    {
        // Arrange
        FuelRod spentRod = CreateFuelRod(massKg: 10.0);
        spentRod.Burn(1.0e7, 1.0);
        FuelRod freshRod = CreateFuelRod(massKg: 10.0);
        ReactorCore core = CreateCore(fuelRods: [spentRod, freshRod]);

        // Act
        IReadOnlyList<RadioactiveWaste> waste = core.UnloadSpentRods();

        // Assert
        Assert.Single(core.FuelRods);
        Assert.Same(freshRod, core.FuelRods[0]);
        Assert.Single(waste);
        Assert.True(waste[0].MassKg > 0.0);
    }

    [Fact]
    public void Constructor_EmptyRods_Throws()
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentException>(() =>
            new ReactorCore([], [new ControlRod()], CreateModerator(), DefaultProperties));
        Assert.Throws<ArgumentException>(() =>
            new ReactorCore([CreateFuelRod()], [], CreateModerator(), DefaultProperties));
    }
}