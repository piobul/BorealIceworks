using BorealIceworks.Core.Reactors;
using Xunit;

namespace BorealIceworks.Tests.Reactors;

public sealed class ControlRodTests
{
    [Fact]
    public void NewControlRod_IsFullyInserted()
    {
        // Arrange & Act
        var rod = new ControlRod();

        // Assert
        Assert.Equal(1.0, rod.InsertionRatio);
    }

    [Theory]
    [InlineData(-1.0, 0.0)]
    [InlineData(-0.001, 0.0)]
    [InlineData(1.001, 1.0)]
    [InlineData(2.5, 1.0)]
    public void Insert_OutOfRange_ClampsToUnitInterval(double requestedRatio, double expectedRatio)
    {
        // Arrange
        var rod = new ControlRod();

        // Act
        rod.Insert(requestedRatio);

        // Assert
        Assert.Equal(expectedRatio, rod.InsertionRatio);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Insert_NonFinite_ThrowsAndKeepsPosition(double invalidRatio)
    {
        // Arrange
        var rod = new ControlRod();
        rod.Insert(0.4);

        // Act
        Assert.Throws<ArgumentOutOfRangeException>(() => rod.Insert(invalidRatio));

        // Assert
        Assert.Equal(0.4, rod.InsertionRatio);
    }
}