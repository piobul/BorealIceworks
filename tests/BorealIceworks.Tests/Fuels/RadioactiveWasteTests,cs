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
}