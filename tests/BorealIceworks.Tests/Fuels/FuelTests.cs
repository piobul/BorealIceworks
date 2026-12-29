using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Fuels;
using Xunit;

namespace BorealIceworks.Tests.Fuels;

public sealed class FuelTests
{
    [Fact]
    public void Consume_MoreThanRemaining_ClampsToZeroMass()
    {
        // Arrange
        FuelProperties properties = PhysicsConfig.Default.UraniumFuel;
        var fuel = new UraniumFuel(25.0, 0.04, "LEU", properties);

        // Act
        RadioactiveWaste waste = fuel.Consume(100.0);

        // Assert
        Assert.Equal(25.0, fuel.InitialMassKg);
        Assert.Equal(0.0, fuel.MassKg);
        Assert.True(fuel.IsDepleted);
        Assert.Equal(25.0, waste.MassKg);
        Assert.Equal(25.0 * properties.WasteActivityBqPerKg, waste.InitialActivityBq);
        Assert.Equal(25.0 * properties.WasteActivityBqPerKg, waste.GetRemainingActivity(0.0));
        Assert.Equal(
            25.0 * properties.WasteActivityBqPerKg * 0.5,
            waste.GetRemainingActivity(properties.WasteHalfLifeSeconds),
            6);
    }

    [Fact]
    public void Consume_EmptyFuel_ReturnsZeroWaste()
    {
        // Arrange
        FuelProperties properties = PhysicsConfig.Default.UraniumFuel;
        var fuel = new UraniumFuel(0.0, 0.04, "LEU", properties);

        // Act
        RadioactiveWaste waste = fuel.Consume(10.0);

        // Assert
        Assert.Equal(0.0, fuel.InitialMassKg);
        Assert.Equal(0.0, fuel.MassKg);
        Assert.True(fuel.IsDepleted);
        Assert.Equal(0.0, waste.MassKg);
        Assert.Equal(0.0, waste.InitialActivityBq);
        Assert.Equal(0.0, waste.GetRemainingActivity(0.0));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(-100.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Consume_InvalidMass_ThrowsArgumentOutOfRangeException(double invalidMassKg)
    {
        // Arrange
        var fuel = new UraniumFuel(50.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => fuel.Consume(invalidMassKg));

        // Assert
        Assert.Equal("massKg", exception.ParamName);
    }

    [Fact]
    public void GetThermalPowerMw_ZeroMass_ReturnsZero()
    {
        // Arrange
        var uranium = new UraniumFuel(0.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var mox = new MOXFuel(0.0, 0.002, 0.055, PhysicsConfig.Default.MoxFuel);

        // Act
        double uraniumPowerMw = uranium.GetThermalPowerMw();
        double moxPowerMw = mox.GetThermalPowerMw();

        // Assert
        Assert.Equal(0.0, uraniumPowerMw);
        Assert.Equal(0.0, moxPowerMw);
    }

    [Fact]
    public void GetThermalPowerMw_MoxWithDefaultProperties_ExceedsUranium()
    {
        // Arrange
        const double massKg = 1000.0;
        var uranium = new UraniumFuel(massKg, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var mox = new MOXFuel(massKg, 0.002, 0.055, PhysicsConfig.Default.MoxFuel);

        // Act
        double uraniumPowerMw = uranium.GetThermalPowerMw();
        double moxPowerMw = mox.GetThermalPowerMw();

        // Assert
        Assert.True(moxPowerMw > uraniumPowerMw);
    }

    [Fact]
    public void Consume_MoxWithDefaultProperties_ProducesMoreActivityThanUranium()
    {
        // Arrange
        const double consumedMassKg = 10.0;
        var uranium = new UraniumFuel(100.0, 0.04, "LEU", PhysicsConfig.Default.UraniumFuel);
        var mox = new MOXFuel(100.0, 0.002, 0.055, PhysicsConfig.Default.MoxFuel);

        // Act
        RadioactiveWaste uraniumWaste = uranium.Consume(consumedMassKg);
        RadioactiveWaste moxWaste = mox.Consume(consumedMassKg);

        // Assert
        Assert.Equal(consumedMassKg, uraniumWaste.MassKg);
        Assert.Equal(consumedMassKg, moxWaste.MassKg);
        Assert.True(moxWaste.GetRemainingActivity(0.0) > uraniumWaste.GetRemainingActivity(0.0));
    }

    [Theory]
    [InlineData("FuelProperties_ZeroSpecificPower")]
    [InlineData("FuelProperties_NegativeSpecificPower")]
    [InlineData("FuelProperties_NaNSpecificPower")]
    [InlineData("FuelProperties_InfinitySpecificPower")]
    [InlineData("FuelProperties_NegativeWasteActivity")]
    [InlineData("FuelProperties_NaNWasteActivity")]
    [InlineData("FuelProperties_ZeroHalfLife")]
    [InlineData("FuelProperties_NegativeHalfLife")]
    [InlineData("FuelProperties_InfinityHalfLife")]
    [InlineData("FuelProperties_ZeroEnergyMjPerKg")]
    [InlineData("FuelProperties_NegativeEnergyMjPerKg")]
    [InlineData("FuelProperties_NaNEnergyMjPerKg")]
    [InlineData("FuelProperties_InfinityEnergyMjPerKg")]
    [InlineData("FuelProperties_ZeroXenonBuildupFactor")]
    [InlineData("FuelProperties_NegativeXenonBuildupFactor")]
    [InlineData("FuelProperties_NaNXenonBuildupFactor")]
    [InlineData("FuelProperties_InfinityXenonBuildupFactor")]
    [InlineData("Uranium_NegativeMass")]
    [InlineData("Uranium_NaNMass")]
    [InlineData("Uranium_InfinityMass")]
    [InlineData("Uranium_ZeroEnrichment")]
    [InlineData("Uranium_NegativeEnrichment")]
    [InlineData("Uranium_EnrichmentAboveOne")]
    [InlineData("Uranium_NaNEnrichment")]
    [InlineData("Uranium_InfinityEnrichment")]
    [InlineData("Uranium_NullType")]
    [InlineData("Uranium_EmptyType")]
    [InlineData("Uranium_WhitespaceType")]
    [InlineData("Uranium_NullProperties")]
    [InlineData("Mox_NegativePlutonium")]
    [InlineData("Mox_PlutoniumAboveOne")]
    [InlineData("Mox_NaNPlutonium")]
    [InlineData("Mox_InfinityPlutonium")]
    [InlineData("Mox_EnrichmentPlusPlutoniumAboveOne")]
    [InlineData("Mox_NullProperties")]
    [InlineData("Waste_NegativeMass")]
    [InlineData("Waste_NaNMass")]
    [InlineData("Waste_NegativeActivity")]
    [InlineData("Waste_InfinityActivity")]
    [InlineData("Waste_ZeroHalfLife")]
    [InlineData("Waste_NegativeHalfLife")]
    [InlineData("Waste_NaNHalfLife")]
    public void Constructor_InvalidArguments_Throws(string caseName)
    {
        // Arrange
        FuelProperties validProps = PhysicsConfig.Default.UraniumFuel;

        // Act
        Exception? exception = caseName switch
        {
            "FuelProperties_ZeroSpecificPower" => Record.Exception(() => new FuelProperties(0.0, 1.0, 1.0, 1.0e6, 1.0)),
            "FuelProperties_NegativeSpecificPower" => Record.Exception(() => new FuelProperties(-1.0, 1.0, 1.0, 1.0e6, 1.0)),
            "FuelProperties_NaNSpecificPower" => Record.Exception(() => new FuelProperties(double.NaN, 1.0, 1.0, 1.0e6, 1.0)),
            "FuelProperties_InfinitySpecificPower" => Record.Exception(() => new FuelProperties(double.PositiveInfinity, 1.0, 1.0, 1.0e6, 1.0)),
            "FuelProperties_NegativeWasteActivity" => Record.Exception(() => new FuelProperties(1.0, -0.1, 1.0, 1.0e6, 1.0)),
            "FuelProperties_NaNWasteActivity" => Record.Exception(() => new FuelProperties(1.0, double.NaN, 1.0, 1.0e6, 1.0)),
            "FuelProperties_ZeroHalfLife" => Record.Exception(() => new FuelProperties(1.0, 1.0, 0.0, 1.0e6, 1.0)),
            "FuelProperties_NegativeHalfLife" => Record.Exception(() => new FuelProperties(1.0, 1.0, -1.0, 1.0e6, 1.0)),
            "FuelProperties_InfinityHalfLife" => Record.Exception(() => new FuelProperties(1.0, 1.0, double.PositiveInfinity, 1.0e6, 1.0)),
            "FuelProperties_ZeroEnergyMjPerKg" => Record.Exception(() => new FuelProperties(1.0, 1.0, 1.0, 0.0, 1.0)),
            "FuelProperties_NegativeEnergyMjPerKg" => Record.Exception(() => new FuelProperties(1.0, 1.0, 1.0, -1.0, 1.0)),
            "FuelProperties_NaNEnergyMjPerKg" => Record.Exception(() => new FuelProperties(1.0, 1.0, 1.0, double.NaN, 1.0)),
            "FuelProperties_InfinityEnergyMjPerKg" => Record.Exception(() => new FuelProperties(1.0, 1.0, 1.0, double.PositiveInfinity, 1.0)),
            "FuelProperties_ZeroXenonBuildupFactor" => Record.Exception(() => new FuelProperties(1.0, 1.0, 1.0, 1.0e6, 0.0)),
            "FuelProperties_NegativeXenonBuildupFactor" => Record.Exception(() => new FuelProperties(1.0, 1.0, 1.0, 1.0e6, -1.0)),
            "FuelProperties_NaNXenonBuildupFactor" => Record.Exception(() => new FuelProperties(1.0, 1.0, 1.0, 1.0e6, double.NaN)),
            "FuelProperties_InfinityXenonBuildupFactor" => Record.Exception(() => new FuelProperties(1.0, 1.0, 1.0, 1.0e6, double.PositiveInfinity)),
            "Uranium_NegativeMass" => Record.Exception(() => new UraniumFuel(-1.0, 0.04, "LEU", validProps)),
            "Uranium_NaNMass" => Record.Exception(() => new UraniumFuel(double.NaN, 0.04, "LEU", validProps)),
            "Uranium_InfinityMass" => Record.Exception(() => new UraniumFuel(double.PositiveInfinity, 0.04, "LEU", validProps)),
            "Uranium_ZeroEnrichment" => Record.Exception(() => new UraniumFuel(10.0, 0.0, "LEU", validProps)),
            "Uranium_NegativeEnrichment" => Record.Exception(() => new UraniumFuel(10.0, -0.01, "LEU", validProps)),
            "Uranium_EnrichmentAboveOne" => Record.Exception(() => new UraniumFuel(10.0, 1.01, "LEU", validProps)),
            "Uranium_NaNEnrichment" => Record.Exception(() => new UraniumFuel(10.0, double.NaN, "LEU", validProps)),
            "Uranium_InfinityEnrichment" => Record.Exception(() => new UraniumFuel(10.0, double.NegativeInfinity, "LEU", validProps)),
            "Uranium_NullType" => Record.Exception(() => new UraniumFuel(10.0, 0.04, null!, validProps)),
            "Uranium_EmptyType" => Record.Exception(() => new UraniumFuel(10.0, 0.04, string.Empty, validProps)),
            "Uranium_WhitespaceType" => Record.Exception(() => new UraniumFuel(10.0, 0.04, "   ", validProps)),
            "Uranium_NullProperties" => Record.Exception(() => new UraniumFuel(10.0, 0.04, "LEU", null!)),
            "Mox_NegativePlutonium" => Record.Exception(() => new MOXFuel(10.0, 0.04, -0.01, validProps)),
            "Mox_PlutoniumAboveOne" => Record.Exception(() => new MOXFuel(10.0, 0.04, 1.01, validProps)),
            "Mox_NaNPlutonium" => Record.Exception(() => new MOXFuel(10.0, 0.04, double.NaN, validProps)),
            "Mox_InfinityPlutonium" => Record.Exception(() => new MOXFuel(10.0, 0.04, double.PositiveInfinity, validProps)),
            "Mox_EnrichmentPlusPlutoniumAboveOne" => Record.Exception(() => new MOXFuel(10.0, 0.6, 0.5, validProps)),
            "Mox_NullProperties" => Record.Exception(() => new MOXFuel(10.0, 0.04, 0.05, null!)),
            "Waste_NegativeMass" => Record.Exception(() => new RadioactiveWaste(-1.0, 1.0, 1.0)),
            "Waste_NaNMass" => Record.Exception(() => new RadioactiveWaste(double.NaN, 1.0, 1.0)),
            "Waste_NegativeActivity" => Record.Exception(() => new RadioactiveWaste(1.0, -1.0, 1.0)),
            "Waste_InfinityActivity" => Record.Exception(() => new RadioactiveWaste(1.0, double.PositiveInfinity, 1.0)),
            "Waste_ZeroHalfLife" => Record.Exception(() => new RadioactiveWaste(1.0, 1.0, 0.0)),
            "Waste_NegativeHalfLife" => Record.Exception(() => new RadioactiveWaste(1.0, 1.0, -1.0)),
            "Waste_NaNHalfLife" => Record.Exception(() => new RadioactiveWaste(1.0, 1.0, double.NaN)),
            _ => throw new ArgumentOutOfRangeException(nameof(caseName), caseName, "Unknown test case.")
        };

        // Assert
        switch (caseName)
        {
            case "Uranium_NullType":
            case "Uranium_NullProperties":
            case "Mox_NullProperties":
                Assert.IsType<ArgumentNullException>(exception);
                break;
            case "Uranium_EmptyType":
            case "Uranium_WhitespaceType":
                Assert.IsType<ArgumentException>(exception);
                break;
            default:
                Assert.IsType<ArgumentOutOfRangeException>(exception);
                break;
        }
    }
}