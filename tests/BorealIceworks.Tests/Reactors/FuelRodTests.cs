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
        var rod = new FuelRod(fuel, 250.0, 20.0);

        // Act
        rod.Heat(50.0, 2.0);

        // Assert
        Assert.Equal(255.0, rod.TemperatureC, 12);
    }

    [Fact]
    public void Cool_PositiveInput_DecreasesTemperatureIncludingBelowZero()
    {
        // Arrange
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, 10.0, 5.0);

        // Act
        rod.Cool(100.0, 2.0);

        // Assert
        Assert.True(rod.TemperatureC < 0.0);
        Assert.Equal(-30.0, rod.TemperatureC, 12);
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
        var rod = new FuelRod(fuel, 120.0, 10.0);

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
        var rod = new FuelRod(fuel, 120.0, 10.0);

        // Act
        rod.Burn(powerMw, dtSeconds);

        // Assert
        Assert.Equal(100.0, rod.Fuel.MassKg);
        Assert.Equal(1.0, rod.RemainingFuelRatio);
        Assert.Equal(0.0, rod.AccumulatedWaste.MassKg);
        Assert.Equal(0.0, rod.AccumulatedWaste.InitialActivityBq);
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
        var rod = new FuelRod(fuel, 300.0, 10.0);
        rod.Burn(250.0, 1000.0);
        double tempBefore = rod.TemperatureC;
        double massBefore = rod.Fuel.MassKg;
        double wasteMassBefore = rod.AccumulatedWaste.MassKg;
        double wasteActivityBefore = rod.AccumulatedWaste.InitialActivityBq;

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
        Assert.Equal(wasteMassBefore, rod.AccumulatedWaste.MassKg);
        Assert.Equal(wasteActivityBefore, rod.AccumulatedWaste.InitialActivityBq);
    }

    [Fact]
    public void Burn_ConsumesMassFromEnergyAndAccumulatesWaste()
    {
        // Arrange
        FuelProperties properties = PhysicsConfig.Default.UraniumFuel;
        var fuel = new UraniumFuel(100.0, 0.04, "LEU", properties);
        var rod = new FuelRod(fuel, 300.0, 10.0);

        // Act
        rod.Burn(50.0, 1000.0);

        // Assert
        Assert.Equal(99.95, rod.Fuel.MassKg, 12);
        Assert.Equal(0.9995, rod.RemainingFuelRatio, 12);
        Assert.Equal(0.05, rod.AccumulatedWaste.MassKg, 12);
        Assert.Equal(0.05 * properties.WasteActivityBqPerKg, rod.AccumulatedWaste.InitialActivityBq, 6);
        Assert.Equal(
            0.05 * properties.WasteActivityBqPerKg * 0.5,
            rod.AccumulatedWaste.GetRemainingActivity(properties.WasteHalfLifeSeconds),
            6);
    }

    [Fact]
    public void Burn_MultipleCalls_SumsMassAndActivityAndKeepsFirstHalfLife()
    {
        // Arrange
        FuelProperties properties = PhysicsConfig.Default.MoxFuel;
        var fuel = new MOXFuel(10.0, 0.002, 0.055, properties);
        var rod = new FuelRod(fuel, 280.0, 10.0);

        // Act
        rod.Burn(250.0, 1000.0);
        rod.Burn(500.0, 1000.0);

        // Assert
        Assert.Equal(9.25, rod.Fuel.MassKg, 12);
        Assert.Equal(0.75, rod.AccumulatedWaste.MassKg, 12);
        Assert.Equal(2.25e13, rod.AccumulatedWaste.InitialActivityBq, 6);
        Assert.Equal(
            2.25e13 * 0.5,
            rod.AccumulatedWaste.GetRemainingActivity(properties.WasteHalfLifeSeconds),
            6);
    }

    [Fact]
    public void Burn_MoreThanRemaining_ClampsWasteAndDepletesFuel()
    {
        // Arrange
        FuelProperties properties = PhysicsConfig.Default.UraniumFuel;
        var fuel = new UraniumFuel(0.5, 0.04, "LEU", properties);
        var rod = new FuelRod(fuel, 300.0, 10.0);

        // Act
        rod.Burn(1000.0, 1000.0);
        rod.Burn(1000.0, 1000.0);

        // Assert
        Assert.Equal(0.0, rod.Fuel.MassKg);
        Assert.True(rod.Fuel.IsDepleted);
        Assert.Equal(0.0, rod.RemainingFuelRatio);
        Assert.Equal(0.5, rod.AccumulatedWaste.MassKg, 12);
        Assert.Equal(0.5 * properties.WasteActivityBqPerKg, rod.AccumulatedWaste.InitialActivityBq, 6);
        Assert.Equal(
            0.5 * properties.WasteActivityBqPerKg * 0.5,
            rod.AccumulatedWaste.GetRemainingActivity(properties.WasteHalfLifeSeconds),
            6);
    }

    [Fact]
    public void RemainingFuelRatio_ZeroInitialMass_ReturnsZero()
    {
        // Arrange
        var fuel = new UraniumFuel(0.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var rod = new FuelRod(fuel, 20.0, 10.0);

        // Act
        double ratio = rod.RemainingFuelRatio;

        // Assert
        Assert.Equal(0.0, fuel.InitialMassKg);
        Assert.True(fuel.IsDepleted);
        Assert.Equal(0.0, ratio);
    }

    [Theory]
    [InlineData("NullFuel")]
    [InlineData("NaNInitialTemp")]
    [InlineData("PosInfInitialTemp")]
    [InlineData("NegInfInitialTemp")]
    [InlineData("ZeroHeatCapacity")]
    [InlineData("NegativeHeatCapacity")]
    [InlineData("NaNHeatCapacity")]
    [InlineData("PosInfHeatCapacity")]
    [InlineData("NegInfHeatCapacity")]
    public void Constructor_InvalidArguments_Throws(string caseName)
    {
        // Arrange
        var validFuel = new UraniumFuel(10.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);

        // Act
        Exception? exception = caseName switch
        {
            "NullFuel" => Record.Exception(() => new FuelRod(null!, 20.0, 10.0)),
            "NaNInitialTemp" => Record.Exception(() => new FuelRod(validFuel, double.NaN, 10.0)),
            "PosInfInitialTemp" => Record.Exception(() => new FuelRod(validFuel, double.PositiveInfinity, 10.0)),
            "NegInfInitialTemp" => Record.Exception(() => new FuelRod(validFuel, double.NegativeInfinity, 10.0)),
            "ZeroHeatCapacity" => Record.Exception(() => new FuelRod(validFuel, 20.0, 0.0)),
            "NegativeHeatCapacity" => Record.Exception(() => new FuelRod(validFuel, 20.0, -1.0)),
            "NaNHeatCapacity" => Record.Exception(() => new FuelRod(validFuel, 20.0, double.NaN)),
            "PosInfHeatCapacity" => Record.Exception(() => new FuelRod(validFuel, 20.0, double.PositiveInfinity)),
            "NegInfHeatCapacity" => Record.Exception(() => new FuelRod(validFuel, 20.0, double.NegativeInfinity)),
            _ => throw new ArgumentOutOfRangeException(nameof(caseName), caseName, "Unknown test case.")
        };

        // Assert
        if (caseName == "NullFuel")
        {
            Assert.IsType<ArgumentNullException>(exception);
        }
        else
        {
            Assert.IsType<ArgumentOutOfRangeException>(exception);
        }
    }
}