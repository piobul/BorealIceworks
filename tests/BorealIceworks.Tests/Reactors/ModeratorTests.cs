using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Reactors;
using Xunit;

namespace BorealIceworks.Tests.Reactors;

public sealed class ModeratorTests
{
    [Theory]
    [InlineData(ModeratorType.LightWater, 100.0, 1.0)]
    [InlineData(ModeratorType.HeavyWater, 100.0, 0.95)]
    [InlineData(ModeratorType.Graphite, 100.0, 0.9)]
    [InlineData(ModeratorType.LightWater, 0.0, 1.0)]
    public void Moderate_AppliesConfiguredEfficiency(
        ModeratorType type,
        double neutronFlux,
        double expectedEfficiency)
    {
        // Arrange
        IReadOnlyDictionary<ModeratorType, double> efficiencies = PhysicsConfig.Default.Moderator.GetEfficiencies();
        var moderator = new Moderator(type, efficiencies);
        double expectedFlux = neutronFlux * expectedEfficiency;

        // Act
        double actualFlux = moderator.Moderate(neutronFlux);

        // Assert
        Assert.Equal(type, moderator.Type);
        Assert.Equal(expectedFlux, actualFlux, 12);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(-100.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Moderate_InvalidFlux_ThrowsArgumentOutOfRangeException(double invalidFlux)
    {
        // Arrange
        var moderator = new Moderator(
            ModeratorType.LightWater,
            PhysicsConfig.Default.Moderator.GetEfficiencies());

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => moderator.Moderate(invalidFlux));

        // Assert
        Assert.Equal("neutronFlux", exception.ParamName);
    }

    [Fact]
    public void Constructor_TypeMissingFromDictionary_ThrowsArgumentException()
    {
        // Arrange
        var incompleteEfficiencies = new Dictionary<ModeratorType, double>
        {
            [ModeratorType.LightWater] = 1.0,
            [ModeratorType.HeavyWater] = 0.95
        };

        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new Moderator(ModeratorType.Graphite, incompleteEfficiencies));

        // Assert
        Assert.Equal("efficiencies", exception.ParamName);
    }

    [Fact]
    public void Constructor_UndefinedType_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        const ModeratorType undefinedType = (ModeratorType)999;
        IReadOnlyDictionary<ModeratorType, double> efficiencies = PhysicsConfig.Default.Moderator.GetEfficiencies();

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Moderator(undefinedType, efficiencies));

        // Assert
        Assert.Equal("type", exception.ParamName);
    }

    [Fact]
    public void Constructor_NullEfficiencies_ThrowsArgumentNullException()
    {
        // Arrange & Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new Moderator(ModeratorType.LightWater, null!));

        // Assert
        Assert.Equal("efficiencies", exception.ParamName);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.5)]
    [InlineData(1.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_InvalidEfficiencyInDictionary_ThrowsArgumentOutOfRangeException(double invalidEfficiency)
    {
        // Arrange
        var efficiencies = new Dictionary<ModeratorType, double>
        {
            [ModeratorType.Graphite] = invalidEfficiency
        };

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Moderator(ModeratorType.Graphite, efficiencies));

        // Assert
        Assert.Equal("efficiencies", exception.ParamName);
    }

    [Theory]
    [InlineData("lightWaterEfficiency", 0.0)]
    [InlineData("lightWaterEfficiency", 1.01)]
    [InlineData("heavyWaterEfficiency", -0.1)]
    [InlineData("heavyWaterEfficiency", double.NaN)]
    [InlineData("graphiteEfficiency", double.PositiveInfinity)]
    [InlineData("graphiteEfficiency", double.NegativeInfinity)]
    public void ModeratorProperties_InvalidEfficiency_ThrowsArgumentOutOfRangeException(
        string paramName,
        double invalidValue)
    {
        // Arrange
        double lightWater = paramName == "lightWaterEfficiency" ? invalidValue : 1.0;
        double heavyWater = paramName == "heavyWaterEfficiency" ? invalidValue : 0.95;
        double graphite = paramName == "graphiteEfficiency" ? invalidValue : 0.9;

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new ModeratorProperties(lightWater, heavyWater, graphite));

        // Assert
        Assert.Equal(paramName, exception.ParamName);
    }

    [Fact]
    public void GetEfficiencies_ReturnsReadOnlyDictionaryWithAllValues()
    {
        // Arrange
        ModeratorProperties properties = PhysicsConfig.Default.Moderator;

        // Act
        IReadOnlyDictionary<ModeratorType, double> efficiencies = properties.GetEfficiencies();

        // Assert
        Assert.False(efficiencies is Dictionary<ModeratorType, double>);
        Assert.Equal(properties.LightWaterEfficiency, efficiencies[ModeratorType.LightWater]);
        Assert.Equal(properties.HeavyWaterEfficiency, efficiencies[ModeratorType.HeavyWater]);
        Assert.Equal(properties.GraphiteEfficiency, efficiencies[ModeratorType.Graphite]);
    }
}