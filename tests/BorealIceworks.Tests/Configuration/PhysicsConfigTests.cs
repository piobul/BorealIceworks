using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Reactors;
using Xunit;

namespace BorealIceworks.Tests.Configuration;

public sealed class PhysicsConfigTests
{
    public static TheoryData<string, double> NonFiniteValues()
    {
        var data = new TheoryData<string, double>();
        string[] doubleParameters =
        [
            "fixedStepSeconds",
            "gameSecondsPerRealSecond",
            "scramRecoveryTemperatureC",
            "startupPowerThresholdMw",
            "shutdownPowerThresholdMw",
            "overheatClearTemperatureC",
            "frozenThawTemperatureC",
            "meltdownTemperatureC",
            "meltdownDurationSeconds"
        ];
        double[] invalidValues = [double.NaN, double.PositiveInfinity, double.NegativeInfinity];

        foreach (string paramName in doubleParameters)
        {
            foreach (double value in invalidValues)
            {
                data.Add(paramName, value);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(NonFiniteValues))]
    public void Constructor_NonFiniteValue_ThrowsArgumentOutOfRangeException(string paramName, double invalidValue)
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateWithDoubleOverride(baseline, paramName, invalidValue));

        // Assert
        Assert.Equal(paramName, exception.ParamName);
    }

    [Theory]
    [InlineData("uraniumFuel")]
    [InlineData("moxFuel")]
    public void Constructor_NullFuelProperties_ThrowsArgumentNullException(string paramName)
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new PhysicsConfig(
            baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            baseline.GameSecondsPerRealSecond,
            baseline.ScramRecoveryTemperatureC,
            baseline.StartupPowerThresholdMw,
            baseline.ShutdownPowerThresholdMw,
            baseline.OverheatClearTemperatureC,
            baseline.FrozenThawTemperatureC,
            baseline.MeltdownTemperatureC,
            baseline.MeltdownDurationSeconds,
            paramName == "uraniumFuel" ? null! : baseline.UraniumFuel,
            paramName == "moxFuel" ? null! : baseline.MoxFuel,
            baseline.Moderator,
            baseline.FuelRod,
            baseline.ReactorCore,
            baseline.ControlRoom,
            baseline.Cooling,
            baseline.PowerConversion,
            baseline.PowerGrid));

        // Assert
        Assert.Equal(paramName, exception.ParamName);
    }

    [Fact]
    public void Constructor_NullModeratorProperties_ThrowsArgumentNullException()
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new PhysicsConfig(
            baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            baseline.GameSecondsPerRealSecond,
            baseline.ScramRecoveryTemperatureC,
            baseline.StartupPowerThresholdMw,
            baseline.ShutdownPowerThresholdMw,
            baseline.OverheatClearTemperatureC,
            baseline.FrozenThawTemperatureC,
            baseline.MeltdownTemperatureC,
            baseline.MeltdownDurationSeconds,
            baseline.UraniumFuel,
            baseline.MoxFuel,
            null!,
            baseline.FuelRod,
            baseline.ReactorCore,
            baseline.ControlRoom,
            baseline.Cooling,
            baseline.PowerConversion,
            baseline.PowerGrid));

        // Assert
        Assert.Equal("moderator", exception.ParamName);
    }

    [Fact]
    public void Constructor_NullFuelRodProperties_ThrowsArgumentNullException()
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new PhysicsConfig(
            baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            baseline.GameSecondsPerRealSecond,
            baseline.ScramRecoveryTemperatureC,
            baseline.StartupPowerThresholdMw,
            baseline.ShutdownPowerThresholdMw,
            baseline.OverheatClearTemperatureC,
            baseline.FrozenThawTemperatureC,
            baseline.MeltdownTemperatureC,
            baseline.MeltdownDurationSeconds,
            baseline.UraniumFuel,
            baseline.MoxFuel,
            baseline.Moderator,
            null!,
            baseline.ReactorCore,
            baseline.ControlRoom,
            baseline.Cooling,
            baseline.PowerConversion,
            baseline.PowerGrid));

        // Assert
        Assert.Equal("fuelRod", exception.ParamName);
    }

    [Fact]
    public void Constructor_NullReactorCoreProperties_ThrowsArgumentNullException()
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new PhysicsConfig(
            baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            baseline.GameSecondsPerRealSecond,
            baseline.ScramRecoveryTemperatureC,
            baseline.StartupPowerThresholdMw,
            baseline.ShutdownPowerThresholdMw,
            baseline.OverheatClearTemperatureC,
            baseline.FrozenThawTemperatureC,
            baseline.MeltdownTemperatureC,
            baseline.MeltdownDurationSeconds,
            baseline.UraniumFuel,
            baseline.MoxFuel,
            baseline.Moderator,
            baseline.FuelRod,
            null!,
            baseline.ControlRoom,
            baseline.Cooling,
            baseline.PowerConversion,
            baseline.PowerGrid));

        // Assert
        Assert.Equal("reactorCore", exception.ParamName);
    }

    [Fact]
    public void Constructor_NullControlRoomProperties_ThrowsArgumentNullException()
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new PhysicsConfig(
            baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            baseline.GameSecondsPerRealSecond,
            baseline.ScramRecoveryTemperatureC,
            baseline.StartupPowerThresholdMw,
            baseline.ShutdownPowerThresholdMw,
            baseline.OverheatClearTemperatureC,
            baseline.FrozenThawTemperatureC,
            baseline.MeltdownTemperatureC,
            baseline.MeltdownDurationSeconds,
            baseline.UraniumFuel,
            baseline.MoxFuel,
            baseline.Moderator,
            baseline.FuelRod,
            baseline.ReactorCore,
            null!,
            baseline.Cooling,
            baseline.PowerConversion,
            baseline.PowerGrid));

        // Assert
        Assert.Equal("controlRoom", exception.ParamName);
    }

    [Fact]
    public void Constructor_NullCoolingProperties_ThrowsArgumentNullException()
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new PhysicsConfig(
            baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            baseline.GameSecondsPerRealSecond,
            baseline.ScramRecoveryTemperatureC,
            baseline.StartupPowerThresholdMw,
            baseline.ShutdownPowerThresholdMw,
            baseline.OverheatClearTemperatureC,
            baseline.FrozenThawTemperatureC,
            baseline.MeltdownTemperatureC,
            baseline.MeltdownDurationSeconds,
            baseline.UraniumFuel,
            baseline.MoxFuel,
            baseline.Moderator,
            baseline.FuelRod,
            baseline.ReactorCore,
            baseline.ControlRoom,
            null!,
            baseline.PowerConversion,
            baseline.PowerGrid));

        // Assert
        Assert.Equal("cooling", exception.ParamName);
    }

    [Fact]
    public void Constructor_NullPowerConversionProperties_ThrowsArgumentNullException()
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new PhysicsConfig(
            baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            baseline.GameSecondsPerRealSecond,
            baseline.ScramRecoveryTemperatureC,
            baseline.StartupPowerThresholdMw,
            baseline.ShutdownPowerThresholdMw,
            baseline.OverheatClearTemperatureC,
            baseline.FrozenThawTemperatureC,
            baseline.MeltdownTemperatureC,
            baseline.MeltdownDurationSeconds,
            baseline.UraniumFuel,
            baseline.MoxFuel,
            baseline.Moderator,
            baseline.FuelRod,
            baseline.ReactorCore,
            baseline.ControlRoom,
            baseline.Cooling,
            null!,
            baseline.PowerGrid));

        // Assert
        Assert.Equal("powerConversion", exception.ParamName);
    }

    [Fact]
    public void Constructor_NullPowerGridProperties_ThrowsArgumentNullException()
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new PhysicsConfig(
            baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            baseline.GameSecondsPerRealSecond,
            baseline.ScramRecoveryTemperatureC,
            baseline.StartupPowerThresholdMw,
            baseline.ShutdownPowerThresholdMw,
            baseline.OverheatClearTemperatureC,
            baseline.FrozenThawTemperatureC,
            baseline.MeltdownTemperatureC,
            baseline.MeltdownDurationSeconds,
            baseline.UraniumFuel,
            baseline.MoxFuel,
            baseline.Moderator,
            baseline.FuelRod,
            baseline.ReactorCore,
            baseline.ControlRoom,
            baseline.Cooling,
            baseline.PowerConversion,
            null!));

        // Assert
        Assert.Equal("powerGrid", exception.ParamName);
    }

    [Theory]
    [InlineData(350.0, 0.0)]
    [InlineData(300.0, 0.0)]
    [InlineData(800.0, 0.0)]
    [InlineData(850.0, 0.0)]
    [InlineData(400.0, 5.0)]
    [InlineData(400.0, 6.0)]
    public void Constructor_UnorderedEntryThresholds_Throws(double overheatEntryC, double frozenEntryC)
    {
        // Arrange
        PhysicsConfig baseline = PhysicsConfig.Default;
        var invalidControlRoom = new ControlRoomProperties(overheatEntryC, frozenEntryC);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new PhysicsConfig(
            baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            baseline.GameSecondsPerRealSecond,
            baseline.ScramRecoveryTemperatureC,
            baseline.StartupPowerThresholdMw,
            baseline.ShutdownPowerThresholdMw,
            baseline.OverheatClearTemperatureC,
            baseline.FrozenThawTemperatureC,
            baseline.MeltdownTemperatureC,
            baseline.MeltdownDurationSeconds,
            baseline.UraniumFuel,
            baseline.MoxFuel,
            baseline.Moderator,
            baseline.FuelRod,
            baseline.ReactorCore,
            invalidControlRoom,
            baseline.Cooling,
            baseline.PowerConversion,
            baseline.PowerGrid));
    }

    private static PhysicsConfig CreateWithDoubleOverride(PhysicsConfig baseline, string paramName, double value) =>
        new(
            paramName == "fixedStepSeconds" ? value : baseline.FixedStepSeconds,
            baseline.MaxStepsPerUpdate,
            paramName == "gameSecondsPerRealSecond" ? value : baseline.GameSecondsPerRealSecond,
            paramName == "scramRecoveryTemperatureC" ? value : baseline.ScramRecoveryTemperatureC,
            paramName == "startupPowerThresholdMw" ? value : baseline.StartupPowerThresholdMw,
            paramName == "shutdownPowerThresholdMw" ? value : baseline.ShutdownPowerThresholdMw,
            paramName == "overheatClearTemperatureC" ? value : baseline.OverheatClearTemperatureC,
            paramName == "frozenThawTemperatureC" ? value : baseline.FrozenThawTemperatureC,
            paramName == "meltdownTemperatureC" ? value : baseline.MeltdownTemperatureC,
            paramName == "meltdownDurationSeconds" ? value : baseline.MeltdownDurationSeconds,
            baseline.UraniumFuel,
            baseline.MoxFuel,
            baseline.Moderator,
            baseline.FuelRod,
            baseline.ReactorCore,
            baseline.ControlRoom,
            baseline.Cooling,
            baseline.PowerConversion,
            baseline.PowerGrid);
}