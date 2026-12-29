using BorealIceworks.Core.Fuels;
using Xunit;

namespace BorealIceworks.Tests.Fuels;

public sealed class RadioactiveWasteTests
{
    [Fact]
    public void GetRemainingActivity_ZeroElapsed_ReturnsInitialActivity()
    {
        // Arrange
        const double initialActivityBq = 1.0e14;
        const double halfLifeSeconds = 9.5e8;
        var waste = new RadioactiveWaste(10.0, initialActivityBq, halfLifeSeconds);

        // Act
        double remainingActivity = waste.GetRemainingActivity(0.0);

        // Assert
        Assert.Equal(initialActivityBq, remainingActivity);
    }

    [Fact]
    public void GetRemainingActivity_OneHalfLife_ReturnsHalf()
    {
        // Arrange
        const double initialActivityBq = 1.0e14;
        const double halfLifeSeconds = 9.5e8;
        var waste = new RadioactiveWaste(10.0, initialActivityBq, halfLifeSeconds);

        // Act
        double remainingActivity = waste.GetRemainingActivity(halfLifeSeconds);

        // Assert
        Assert.Equal(initialActivityBq * 0.5, remainingActivity, 6);
    }

    [Fact]
    public void GetRemainingActivity_IncreasingTime_NeverIncreases()
    {
        // Arrange
        const double initialActivityBq = 1.0e14;
        const double halfLifeSeconds = 9.5e8;
        var waste = new RadioactiveWaste(10.0, initialActivityBq, halfLifeSeconds);
        double[] sampleTimes =
        [
            0.0,
            1.0,
            1_000.0,
            halfLifeSeconds * 0.5,
            halfLifeSeconds,
            halfLifeSeconds * 2.0,
            halfLifeSeconds * 10.0,
            halfLifeSeconds * 1_000.0
        ];
        var activities = new double[sampleTimes.Length];

        // Act
        for (int i = 0; i < sampleTimes.Length; i++)
        {
            activities[i] = waste.GetRemainingActivity(sampleTimes[i]);
        }

        // Assert
        for (int i = 1; i < activities.Length; i++)
        {
            Assert.True(activities[i] <= activities[i - 1]);
            Assert.True(double.IsFinite(activities[i]) && activities[i] >= 0.0);
        }
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void GetRemainingActivity_InvalidElapsed_ThrowsArgumentOutOfRangeException(double invalidElapsedSeconds)
    {
        // Arrange
        var waste = new RadioactiveWaste(10.0, 1.0e13, 9.5e8);

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => waste.GetRemainingActivity(invalidElapsedSeconds));

        // Assert
        Assert.Equal("elapsedSeconds", exception.ParamName);
    }

    [Fact]
    public void Combine_SameHalfLife_SumsMassAndActivity()
    {
        // Arrange
        const double halfLifeSeconds = 9.5e8;
        var first = new RadioactiveWaste(2.5, 1.0e13, halfLifeSeconds);
        var second = new RadioactiveWaste(1.5, 3.0e13, halfLifeSeconds);

        // Act
        RadioactiveWaste combined = first.Combine(second);

        // Assert
        Assert.NotSame(first, combined);
        Assert.NotSame(second, combined);
        Assert.Equal(4.0, combined.MassKg, 12);
        Assert.Equal(4.0e13, combined.InitialActivityBq, 6);
        Assert.Equal(2.0e13, combined.GetRemainingActivity(halfLifeSeconds), 6);
        Assert.Equal(2.5, first.MassKg);
        Assert.Equal(1.0e13, first.InitialActivityBq);
        Assert.Equal(1.5, second.MassKg);
        Assert.Equal(3.0e13, second.InitialActivityBq);
    }

    [Fact]
    public void Combine_DifferentHalfLife_ThrowsArgumentException()
    {
        // Arrange
        var first = new RadioactiveWaste(2.5, 1.0e13, 9.5e8);
        var second = new RadioactiveWaste(1.5, 3.0e13, 1.5e9);

        // Act
        var exception = Assert.Throws<ArgumentException>(() => first.Combine(second));

        // Assert
        Assert.Equal("other", exception.ParamName);
    }

    [Fact]
    public void Combine_Null_ThrowsArgumentNullException()
    {
        // Arrange
        var waste = new RadioactiveWaste(2.5, 1.0e13, 9.5e8);

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => waste.Combine(null!));

        // Assert
        Assert.Equal("other", exception.ParamName);
    }
}