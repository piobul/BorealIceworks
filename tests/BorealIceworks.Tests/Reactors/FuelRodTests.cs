using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Reactors;
using Xunit;

namespace BorealIceworks.Tests.Reactors;

public sealed class FuelRodTests
{
    [Fact]
    public void Heat_PositiveInput_IncreasesTemperatureByExpectedDelta()
    {
        // Arrange
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, new FuelRodProperties(20.0, 250.0, -50.0, 3000.0));

        // Act
        rod.Heat(50.0, 2.0);

        // Assert
        Assert.Equal(255.0, rod.TemperatureC, 12);
    }

    [Fact]
    public void Heat_HugePower_ClampsToMaxTemperature()
    {
        // Arrange
        FuelRodProperties properties = PhysicsConfig.Default.FuelRod;
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, properties);

        // Act
        rod.Heat(double.MaxValue, 10.0);

        // Assert
        Assert.Equal(properties.MaxTemperatureC, rod.TemperatureC);
    }

    [Fact]
    public void Cool_PositiveInput_DecreasesTemperatureIncludingBelowZero()
    {
        // Arrange
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, new FuelRodProperties(5.0, 10.0, -50.0, 3000.0));

        // Act
        rod.Cool(100.0, 2.0);

        // Assert
        Assert.True(rod.TemperatureC < 0.0);
        Assert.Equal(-30.0, rod.TemperatureC, 12);
    }

    [Fact]
    public void Cool_HugePower_ClampsToMinTemperature()
    {
        // Arrange
        FuelRodProperties properties = PhysicsConfig.Default.FuelRod;
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, properties);

        // Act
        rod.Cool(double.MaxValue, 10.0);

        // Assert
        Assert.Equal(properties.MinTemperatureC, rod.TemperatureC);
    }

    [Fact]
    public void NewFuelRod_HasNoAccumulatedWaste()
    {
        // Arrange
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);

        // Act
        var rod = new FuelRod(fuel, PhysicsConfig.Default.FuelRod);

        // Assert
        Assert.Null(rod.AccumulatedWaste);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-10.0, 1.0)]
    [InlineData(10.0, 0.0)]
    [InlineData(10.0, -2.0)]
    public void HeatAndCool_NonPositiveInput_NoChange(double powerMw, double dtSeconds)
    {
        // Arrange
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, new FuelRodProperties(10.0, 120.0, -50.0, 3000.0));

        // Act
        rod.Heat(powerMw, dtSeconds);
        rod.Cool(powerMw, dtSeconds);

        // Assert
        Assert.Equal(120.0, rod.TemperatureC);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-10.0, 1.0)]
    [InlineData(10.0, 0.0)]
    [InlineData(10.0, -2.0)]
    public void Burn_NonPositiveInput_NoChange(double powerMw, double dtSeconds)
    {
        // Arrange
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, new FuelRodProperties(10.0, 120.0, -50.0, 3000.0));

        // Act
        rod.Burn(powerMw, dtSeconds);

        // Assert
        Assert.Equal(100.0, rod.Fuel.MassKg);
        Assert.Equal(1.0, rod.RemainingFuelRatio);
        Assert.Null(rod.AccumulatedWaste);
    }

    [Theory]
    [InlineData("Heat", double.NaN, 1.0)]
    [InlineData("Heat", double.PositiveInfinity, 1.0)]
    [InlineData("Heat", double.NegativeInfinity, 1.0)]
    [InlineData("Heat", 0.0, double.NaN)]
    [InlineData("Heat", -1.0, double.PositiveInfinity)]
    [InlineData("Heat", 10.0, double.NegativeInfinity)]
    [InlineData("Cool", double.NaN, 1.0)]
    [InlineData("Cool", double.PositiveInfinity, 1.0)]
    [InlineData("Cool", double.NegativeInfinity, 1.0)]
    [InlineData("Cool", 0.0, double.NaN)]
    [InlineData("Cool", -1.0, double.PositiveInfinity)]
    [InlineData("Cool", 10.0, double.NegativeInfinity)]
    [InlineData("Burn", double.NaN, 1.0)]
    [InlineData("Burn", double.PositiveInfinity, 1.0)]
    [InlineData("Burn", double.NegativeInfinity, 1.0)]
    [InlineData("Burn", 0.0, double.NaN)]
    [InlineData("Burn", -1.0, double.PositiveInfinity)]
    [InlineData("Burn", 10.0, double.NegativeInfinity)]
    public void HeatCoolBurn_NonFiniteInput_ThrowsAndKeepsState(
        string operation,
        double valueMw,
        double dtSeconds)
    {
        // Arrange
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, new FuelRodProperties(10.0, 300.0, -50.0, 3000.0));
        rod.Burn(250.0, 1000.0);
        double tempBefore = rod.TemperatureC;
        double massBefore = rod.Fuel.MassKg;
        RadioactiveWaste wasteBefore = rod.AccumulatedWaste!;
        double wasteMassBefore = wasteBefore.MassKg;
        double wasteActivityBefore = wasteBefore.InitialActivityBq;

        // Act
        Action action = operation switch
        {
            "Heat" => () => rod.Heat(valueMw, dtSeconds),
            "Cool" => () => rod.Cool(valueMw, dtSeconds),
            "Burn" => () => rod.Burn(valueMw, dtSeconds),
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown operation.")
        };

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(action);
        Assert.Equal(tempBefore, rod.TemperatureC);
        Assert.Equal(massBefore, rod.Fuel.MassKg);
        RadioactiveWaste? wasteAfter = rod.AccumulatedWaste;
        Assert.NotNull(wasteAfter);
        Assert.Equal(wasteMassBefore, wasteAfter.MassKg);
        Assert.Equal(wasteActivityBefore, wasteAfter.InitialActivityBq);
    }

    [Fact]
    public void Burn_ConsumesMassFromEnergyAndAccumulatesWaste()
    {
        // Arrange
        FuelProperties properties = PhysicsConfig.Default.UraniumFuel;
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", properties);
        var rod = new FuelRod(fuel, new FuelRodProperties(10.0, 300.0, -50.0, 3000.0));

        // Act
        rod.Burn(50.0, 1000.0);

        // Assert
        Assert.Equal(99.95, rod.Fuel.MassKg, 12);
        Assert.Equal(0.9995, rod.RemainingFuelRatio, 12);
        RadioactiveWaste? waste = rod.AccumulatedWaste;
        Assert.NotNull(waste);
        Assert.Equal(0.05, waste.MassKg, 12);
        Assert.Equal(0.05 * properties.WasteActivityBqPerKg, waste.InitialActivityBq, 6);
        Assert.Equal(
            0.05 * properties.WasteActivityBqPerKg * 0.5,
            waste.GetRemainingActivity(properties.WasteHalfLifeSeconds),
            6);
    }

    [Fact]
    public void Burn_MultipleCalls_SumsMassAndActivityAndKeepsFirstHalfLife()
    {
        // Arrange
        FuelProperties properties = PhysicsConfig.Default.MoxFuel;
        var fuel = new MOXFuel(10.0, 0.002, 0.055, properties);
        var rod = new FuelRod(fuel, new FuelRodProperties(10.0, 280.0, -50.0, 3000.0));

        // Act
        rod.Burn(250.0, 1000.0);
        rod.Burn(500.0, 1000.0);

        // Assert
        Assert.Equal(9.25, rod.Fuel.MassKg, 12);
        RadioactiveWaste? waste = rod.AccumulatedWaste;
        Assert.NotNull(waste);
        Assert.Equal(0.75, waste.MassKg, 12);
        Assert.Equal(2.25e13, waste.InitialActivityBq, 6);
        Assert.Equal(
            2.25e13 * 0.5,
            waste.GetRemainingActivity(properties.WasteHalfLifeSeconds),
            6);
    }

    [Fact]
    public void Burn_MoreThanRemaining_ClampsWasteAndDepletesFuel()
    {
        // Arrange
        FuelProperties properties = PhysicsConfig.Default.UraniumFuel;
        var fuel = new UraniumFuel(0.5, 0.04, "LEU", properties);
        var rod = new FuelRod(fuel, new FuelRodProperties(10.0, 300.0, -50.0, 3000.0));

        // Act
        rod.Burn(1000.0, 1000.0);
        rod.Burn(1000.0, 1000.0);

        // Assert
        Assert.Equal(0.0, rod.Fuel.MassKg);
        Assert.True(rod.Fuel.IsDepleted);
        Assert.Equal(0.0, rod.RemainingFuelRatio);
        RadioactiveWaste? waste = rod.AccumulatedWaste;
        Assert.NotNull(waste);
        Assert.Equal(0.5, waste.MassKg, 12);
        Assert.Equal(0.5 * properties.WasteActivityBqPerKg, waste.InitialActivityBq, 6);
        Assert.Equal(
            0.5 * properties.WasteActivityBqPerKg * 0.5,
            waste.GetRemainingActivity(properties.WasteHalfLifeSeconds),
            6);
    }

    [Fact]
    public void RemainingFuelRatio_ZeroInitialMass_ReturnsZero()
    {
        // Arrange
        var fuel = new UraniumFuel(0.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, new FuelRodProperties(10.0, 20.0, -50.0, 3000.0));

        // Act
        double ratio = rod.RemainingFuelRatio;

        // Assert
        Assert.Equal(0.0, fuel.InitialMassKg);
        Assert.True(fuel.IsDepleted);
        Assert.Equal(0.0, ratio);
    }

    [Theory]
    [InlineData("NullFuel")]
    [InlineData("NullProperties")]
    [InlineData("NaNInitialTemp")]
    [InlineData("PosInfInitialTemp")]
    [InlineData("NegInfInitialTemp")]
    [InlineData("ZeroHeatCapacity")]
    [InlineData("NegativeHeatCapacity")]
    [InlineData("NaNHeatCapacity")]
    [InlineData("PosInfHeatCapacity")]
    [InlineData("NegInfHeatCapacity")]
    [InlineData("NaNMinTemp")]
    [InlineData("PosInfMinTemp")]
    [InlineData("NegInfMinTemp")]
    [InlineData("NaNMaxTemp")]
    [InlineData("PosInfMaxTemp")]
    [InlineData("NegInfMaxTemp")]
    [InlineData("MinEqualsMax")]
    [InlineData("MinGreaterThanMax")]
    [InlineData("InitialBelowMin")]
    [InlineData("InitialAboveMax")]
    public void Constructor_InvalidArguments_Throws(string caseName)
    {
        // Arrange
        var validFuel = new UraniumFuel(10.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        FuelRodProperties validProperties = PhysicsConfig.Default.FuelRod;

        // Act
        Exception? exception = caseName switch
        {
            "NullFuel" => Record.Exception(() => new FuelRod(null!, validProperties)),
            "NullProperties" => Record.Exception(() => new FuelRod(validFuel, null!)),
            "NaNInitialTemp" => Record.Exception(() => new FuelRodProperties(10.0, double.NaN, -50.0, 3000.0)),
            "PosInfInitialTemp" => Record.Exception(() => new FuelRodProperties(10.0, double.PositiveInfinity, -50.0, 3000.0)),
            "NegInfInitialTemp" => Record.Exception(() => new FuelRodProperties(10.0, double.NegativeInfinity, -50.0, 3000.0)),
            "ZeroHeatCapacity" => Record.Exception(() => new FuelRodProperties(0.0, 20.0, -50.0, 3000.0)),
            "NegativeHeatCapacity" => Record.Exception(() => new FuelRodProperties(-1.0, 20.0, -50.0, 3000.0)),
            "NaNHeatCapacity" => Record.Exception(() => new FuelRodProperties(double.NaN, 20.0, -50.0, 3000.0)),
            "PosInfHeatCapacity" => Record.Exception(() => new FuelRodProperties(double.PositiveInfinity, 20.0, -50.0, 3000.0)),
            "NegInfHeatCapacity" => Record.Exception(() => new FuelRodProperties(double.NegativeInfinity, 20.0, -50.0, 3000.0)),
            "NaNMinTemp" => Record.Exception(() => new FuelRodProperties(10.0, 20.0, double.NaN, 3000.0)),
            "PosInfMinTemp" => Record.Exception(() => new FuelRodProperties(10.0, 20.0, double.PositiveInfinity, 3000.0)),
            "NegInfMinTemp" => Record.Exception(() => new FuelRodProperties(10.0, 20.0, double.NegativeInfinity, 3000.0)),
            "NaNMaxTemp" => Record.Exception(() => new FuelRodProperties(10.0, 20.0, -50.0, double.NaN)),
            "PosInfMaxTemp" => Record.Exception(() => new FuelRodProperties(10.0, 20.0, -50.0, double.PositiveInfinity)),
            "NegInfMaxTemp" => Record.Exception(() => new FuelRodProperties(10.0, 20.0, -50.0, double.NegativeInfinity)),
            "MinEqualsMax" => Record.Exception(() => new FuelRodProperties(10.0, 20.0, 20.0, 20.0)),
            "MinGreaterThanMax" => Record.Exception(() => new FuelRodProperties(10.0, 20.0, 100.0, 50.0)),
            "InitialBelowMin" => Record.Exception(() => new FuelRodProperties(10.0, -51.0, -50.0, 3000.0)),
            "InitialAboveMax" => Record.Exception(() => new FuelRodProperties(10.0, 3001.0, -50.0, 3000.0)),
            _ => throw new ArgumentOutOfRangeException(nameof(caseName), caseName, "Unknown test case.")
        };

        // Assert
        if (caseName is "NullFuel" or "NullProperties")
        {
            Assert.IsType<ArgumentNullException>(exception);
        }
        else if (caseName is "MinEqualsMax" or "MinGreaterThanMax")
        {
            Assert.IsType<ArgumentException>(exception);
        }
        else
        {
            Assert.IsType<ArgumentOutOfRangeException>(exception);
        }
    }
}