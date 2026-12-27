using BorealIceworks.Core.Common;
using Xunit;

namespace BorealIceworks.Tests.Common;

public sealed class MathUtilTests
{
    [Fact]
    public void Clamp_ValueBelowMin_ReturnsMin()
    {
        // Arrange
        const double value = -5.0;
        const double min = 0.0;
        const double max = 10.0;

        // Act
        var result = MathUtil.Clamp(value, min, max);

        // Assert
        Assert.Equal(min, result);
    }

    [Fact]
    public void Clamp_ValueAboveMax_ReturnsMax()
    {
        // Arrange
        const double value = 15.0;
        const double min = 0.0;
        const double max = 10.0;

        // Act
        var result = MathUtil.Clamp(value, min, max);

        // Assert
        Assert.Equal(max, result);
    }

    [Theory]
    [InlineData(0.0, 0.0, 10.0)]
    [InlineData(5.0, 0.0, 10.0)]
    [InlineData(10.0, 0.0, 10.0)]
    [InlineData(5.0, 5.0, 5.0)]
    public void Clamp_ValueOnBoundaryOrInside_ReturnsValue(double value, double min, double max)
    {
        // Act
        var result = MathUtil.Clamp(value, min, max);

        // Assert
        Assert.Equal(value, result);
    }

    [Theory]
    [InlineData(double.NaN, 0.0, 10.0, "value")]
    [InlineData(double.PositiveInfinity, 0.0, 10.0, "value")]
    [InlineData(double.NegativeInfinity, 0.0, 10.0, "value")]
    [InlineData(5.0, double.NaN, 10.0, "min")]
    [InlineData(5.0, double.PositiveInfinity, 10.0, "min")]
    [InlineData(5.0, double.NegativeInfinity, 10.0, "min")]
    [InlineData(5.0, 0.0, double.NaN, "max")]
    [InlineData(5.0, 0.0, double.PositiveInfinity, "max")]
    [InlineData(5.0, 0.0, double.NegativeInfinity, "max")]
    public void Clamp_NonFiniteArgument_ThrowsArgumentOutOfRangeException(
        double value,
        double min,
        double max,
        string expectedParamName)
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => MathUtil.Clamp(value, min, max));
        Assert.Equal(expectedParamName, exception.ParamName);
    }

    [Fact]
    public void Clamp_MinGreaterThanMax_ThrowsArgumentException()
    {
        // Arrange
        const double value = 5.0;
        const double min = 10.0;
        const double max = 0.0;

        // Act & Assert
        Assert.Throws<ArgumentException>(() => MathUtil.Clamp(value, min, max));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void IsFinite_NonFiniteValue_ReturnsFalse(double value)
    {
        // Act
        var result = MathUtil.IsFinite(value);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.0)]
    [InlineData(1.0)]
    [InlineData(-42.5)]
    [InlineData(double.MaxValue)]
    [InlineData(double.MinValue)]
    public void IsFinite_FiniteValue_ReturnsTrue(double value)
    {
        // Act
        var result = MathUtil.IsFinite(value);

        // Assert
        Assert.True(result);
    }
}