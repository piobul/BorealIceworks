using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Cooling;
using BorealIceworks.Core.Power;
using Xunit;

namespace BorealIceworks.Tests.Power;

public sealed class PowerConversionTests
{
    private static SecondaryLoop CreateSecondaryLoop(
        double initialTemperatureC,
        double freezeTemperatureC = 0.0,
        double thawTemperatureC = 5.0,
        double boilingTemperatureC = 100.0,
        double minTemperatureC = -50.0,
        double maxTemperatureC = 1000.0)
    {
        CoolingProperties baseline = PhysicsConfig.Default.Cooling;
        var properties = new CoolingProperties(
            baseline.PrimaryHeatTransferMwPerC,
            baseline.PrimaryHeatCapacityMjPerC,
            baseline.PrimaryInitialTemperatureC,
            baseline.SteamGeneratorHeatTransferMwPerC,
            baseline.SecondaryHeatCapacityMjPerC,
            initialTemperatureC,
            baseline.SecondaryAmbientLossMwPerC,
            freezeTemperatureC,
            thawTemperatureC,
            baseline.SteamMassFlowKgPerSecPerC,
            boilingTemperatureC,
            baseline.AntiFreezeHeaterPowerMw,
            baseline.AntiFreezeHeaterPriority,
            baseline.EccsMaxCoolingPowerMw,
            baseline.EccsInitialWaterReserveKg,
            baseline.EccsLatentHeatMjPerKg,
            minTemperatureC,
            maxTemperatureC);

        return new SecondaryLoop(properties);
    }

    [Theory]
    [InlineData(20.0)]
    [InlineData(100.0)]
    [InlineData(-10.0)]
    public void Spin_NoSteamOrFrozenLoop_ProducesZeroPowerAndRpm(double loopTemperatureC)
    {
        // Arrange
        PowerConversionProperties props = PhysicsConfig.Default.PowerConversion;
        var condenser = new Condenser(props);
        var turbine = new Turbine(condenser, props);
        var generator = new Generator(turbine, props);
        SecondaryLoop loop = CreateSecondaryLoop(loopTemperatureC);

        // Act
        double mechanicalMw = turbine.Spin(loop, true, 1.0);

        // Assert
        Assert.Equal(0.0, mechanicalMw);
        Assert.Equal(0.0, turbine.MechanicalPowerMw);
        Assert.Equal(0.0, turbine.Rpm);
        Assert.Equal(0.0, generator.GenerateElectricityMw());
        Assert.Equal(loopTemperatureC, loop.TemperatureC);
    }

    [Fact]
    public void Spin_BoilingLoop_CoolsSecondaryLoopAndMatchesConversionFormulas()
    {
        // Arrange
        PhysicsConfig config = PhysicsConfig.Default;
        PowerConversionProperties props = config.PowerConversion;
        var condenser = new Condenser(props);
        var turbine = new Turbine(condenser, props);
        var generator = new Generator(turbine, props);
        SecondaryLoop loop = CreateSecondaryLoop(200.0);

        double steamFlow = loop.GetSteamMassFlowKgPerSec();
        double expectedHeatMw = steamFlow * props.SteamLatentHeatMjPerKg;
        double expectedCarnot = 1.0 - (2.0 + 273.15) / (200.0 + 273.15);
        double expectedMechMw = expectedHeatMw * expectedCarnot * props.TurbineEfficiencyRatio;
        double expectedRpm = props.TurbineMaxRpm * Math.Clamp(expectedMechMw / props.TurbineRatedPowerMw, 0.0, 1.0);
        double expectedElectricityMw = expectedMechMw * props.GeneratorEfficiencyRatio;
        double expectedLoopTempC = 200.0 - (expectedHeatMw * 1.0) / config.Cooling.SecondaryHeatCapacityMjPerC;

        // Act
        double actualMechMw = turbine.Spin(loop, true, 1.0);

        // Assert
        Assert.Equal(expectedMechMw, actualMechMw, 6);
        Assert.Equal(expectedMechMw, turbine.MechanicalPowerMw, 6);
        Assert.Equal(expectedRpm, turbine.Rpm, 6);
        Assert.Equal(expectedElectricityMw, generator.GenerateElectricityMw(), 6);
        Assert.True(loop.TemperatureC < 200.0);
        Assert.Equal(expectedLoopTempC, loop.TemperatureC, 6);
    }

    [Fact]
    public void Spin_CanFlowFalse_ResetsPowerAndRpmWithoutCoolingLoop()
    {
        // Arrange
        PowerConversionProperties props = PhysicsConfig.Default.PowerConversion;
        var condenser = new Condenser(props);
        var turbine = new Turbine(condenser, props);
        var generator = new Generator(turbine, props);
        SecondaryLoop loop = CreateSecondaryLoop(200.0);
        turbine.Spin(loop, true, 1.0);
        double tempBeforeBlockedSpin = loop.TemperatureC;

        // Act
        double mechanicalMw = turbine.Spin(loop, false, 1.0);

        // Assert
        Assert.Equal(0.0, mechanicalMw);
        Assert.Equal(0.0, turbine.MechanicalPowerMw);
        Assert.Equal(0.0, turbine.Rpm);
        Assert.Equal(0.0, generator.GenerateElectricityMw());
        Assert.Equal(tempBeforeBlockedSpin, loop.TemperatureC);
    }

    [Theory]
    [InlineData(-300.0, -400.0, -390.0, -400.0, -400.0, 1000.0, 0.0, 0.0)]
    [InlineData(-273.15, -400.0, -390.0, -400.0, -400.0, 1000.0, 0.0, 0.0)]
    [InlineData(1.0, -10.0, -5.0, 0.0, -50.0, 1000.0, 0.0, 0.0)]
    [InlineData(1000.0, 0.0, 5.0, 100.0, -50.0, 1000.0, -1.0, 3000.0)]
    public void Spin_ExtremeTemperatures_ReturnsFiniteValues(
        double initialTempC,
        double freezeTempC,
        double thawTempC,
        double boilingTempC,
        double minTempC,
        double maxTempC,
        double expectedMechMwOrNegativeForPositive,
        double expectedRpm)
    {
        // Arrange
        PowerConversionProperties props = PhysicsConfig.Default.PowerConversion;
        var condenser = new Condenser(props);
        var turbine = new Turbine(condenser, props);
        var generator = new Generator(turbine, props);
        SecondaryLoop loop = CreateSecondaryLoop(
            initialTempC,
            freezeTempC,
            thawTempC,
            boilingTempC,
            minTempC,
            maxTempC);

        // Act
        double mechMw = turbine.Spin(loop, true, 1.0);
        double elecMw = generator.GenerateElectricityMw();

        // Assert
        Assert.True(double.IsFinite(mechMw));
        Assert.True(double.IsFinite(turbine.Rpm));
        Assert.True(double.IsFinite(elecMw));
        if (expectedMechMwOrNegativeForPositive < 0.0)
        {
            Assert.True(mechMw > 0.0);
            Assert.True(elecMw > 0.0);
        }
        else
        {
            Assert.Equal(expectedMechMwOrNegativeForPositive, mechMw, 6);
            Assert.Equal(expectedMechMwOrNegativeForPositive, elecMw, 6);
        }

        Assert.Equal(expectedRpm, turbine.Rpm, 6);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void CondenserAndTurbine_NonPositiveDt_ReturnZeroAndLeaveStateUnchanged(double dt)
    {
        // Arrange
        PowerConversionProperties props = PhysicsConfig.Default.PowerConversion;
        var condenser = new Condenser(props);
        var turbine = new Turbine(condenser, props);
        SecondaryLoop loop = CreateSecondaryLoop(200.0);
        turbine.Spin(loop, true, 1.0);
        double previousMechMw = turbine.MechanicalPowerMw;
        double previousRpm = turbine.Rpm;
        double previousTempC = loop.TemperatureC;

        // Act
        double condensedMw = condenser.Condense(10.0, dt);
        double spinResultMw = turbine.Spin(loop, true, dt);

        // Assert
        Assert.Equal(0.0, condensedMw);
        Assert.Equal(0.0, spinResultMw);
        Assert.Equal(previousMechMw, turbine.MechanicalPowerMw);
        Assert.Equal(previousRpm, turbine.Rpm);
        Assert.Equal(previousTempC, loop.TemperatureC);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-1.0)]
    public void Condenser_InvalidSteamFlow_ThrowsArgumentOutOfRangeException(double invalidFlow)
    {
        // Arrange
        var condenser = new Condenser(PhysicsConfig.Default.PowerConversion);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => condenser.Condense(invalidFlow, 1.0));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void CondenserAndTurbine_NonFiniteDt_ThrowsArgumentOutOfRangeException(double invalidDt)
    {
        // Arrange
        PowerConversionProperties props = PhysicsConfig.Default.PowerConversion;
        var condenser = new Condenser(props);
        var turbine = new Turbine(condenser, props);
        SecondaryLoop loop = CreateSecondaryLoop(200.0);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => condenser.Condense(10.0, invalidDt));
        Assert.Throws<ArgumentOutOfRangeException>(() => turbine.Spin(loop, true, invalidDt));
    }

    [Theory]
    [InlineData("steamLatentHeatMjPerKg", 0.0)]
    [InlineData("steamLatentHeatMjPerKg", double.NaN)]
    [InlineData("condenserCoolingWaterTemperatureC", -273.15)]
    [InlineData("condenserCoolingWaterTemperatureC", -300.0)]
    [InlineData("condenserCoolingWaterTemperatureC", double.PositiveInfinity)]
    [InlineData("turbineEfficiencyRatio", 0.0)]
    [InlineData("turbineEfficiencyRatio", 1.01)]
    [InlineData("turbineMaxRpm", 0.0)]
    [InlineData("turbineMaxRpm", -100.0)]
    [InlineData("turbineRatedPowerMw", 0.0)]
    [InlineData("turbineRatedPowerMw", -60.0)]
    [InlineData("generatorEfficiencyRatio", 0.0)]
    [InlineData("generatorEfficiencyRatio", 1.01)]
    public void PowerConversionProperties_InvalidValue_ThrowsArgumentOutOfRangeException(
        string paramName,
        double invalidValue)
    {
        // Arrange
        PowerConversionProperties baseline = PhysicsConfig.Default.PowerConversion;

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new PowerConversionProperties(
            paramName == "steamLatentHeatMjPerKg" ? invalidValue : baseline.SteamLatentHeatMjPerKg,
            paramName == "condenserCoolingWaterTemperatureC" ? invalidValue : baseline.CondenserCoolingWaterTemperatureC,
            paramName == "turbineEfficiencyRatio" ? invalidValue : baseline.TurbineEfficiencyRatio,
            paramName == "turbineMaxRpm" ? invalidValue : baseline.TurbineMaxRpm,
            paramName == "turbineRatedPowerMw" ? invalidValue : baseline.TurbineRatedPowerMw,
            paramName == "generatorEfficiencyRatio" ? invalidValue : baseline.GeneratorEfficiencyRatio));

        // Assert
        Assert.Equal(paramName, exception.ParamName);
    }
}