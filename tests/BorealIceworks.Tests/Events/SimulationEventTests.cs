using BorealIceworks.Core.Events;
using Xunit;

namespace BorealIceworks.Tests.Events;

public sealed class SimulationEventTests
{
    [Fact]
    public void Constructor_ValidArguments_SetsProperties()
    {
        // Arrange
        const double simTimeSeconds = 12.5;
        const EventCategory category = EventCategory.StateChange;
        const EventSeverity severity = EventSeverity.Warning;
        const string message = "Reactor transitioned to overheating alert.";

        // Act
        var simulationEvent = new SimulationEvent(simTimeSeconds, category, severity, message);

        // Assert
        Assert.Equal(simTimeSeconds, simulationEvent.SimTimeSeconds);
        Assert.Equal(category, simulationEvent.Category);
        Assert.Equal(severity, simulationEvent.Severity);
        Assert.Equal(message, simulationEvent.Message);
    }

    [Theory]
    [InlineData(-0.001)]
    [InlineData(-10.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_InvalidSimTime_ThrowsArgumentOutOfRangeException(double invalidSimTime)
    {
        // Arrange
        const EventCategory category = EventCategory.System;
        const EventSeverity severity = EventSeverity.Info;
        const string message = "System check.";

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationEvent(invalidSimTime, category, severity, message));

        // Assert
        Assert.Equal("simTimeSeconds", exception.ParamName);
    }

    [Theory]
    [InlineData((EventCategory)(-1), EventSeverity.Info, "category")]
    [InlineData((EventCategory)999, EventSeverity.Info, "category")]
    [InlineData(EventCategory.System, (EventSeverity)(-1), "severity")]
    [InlineData(EventCategory.System, (EventSeverity)999, "severity")]
    public void Constructor_UndefinedEnumValue_ThrowsArgumentOutOfRangeException(
        EventCategory category,
        EventSeverity severity,
        string expectedParamName)
    {
        // Arrange
        const double simTimeSeconds = 1.0;
        const string message = "Invalid enum test.";

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationEvent(simTimeSeconds, category, severity, message));

        // Assert
        Assert.Equal(expectedParamName, exception.ParamName);
    }

    [Fact]
    public void Constructor_NullMessage_ThrowsArgumentNullException()
    {
        // Arrange
        const double simTimeSeconds = 0.0;
        const EventCategory category = EventCategory.System;
        const EventSeverity severity = EventSeverity.Info;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new SimulationEvent(simTimeSeconds, category, severity, null!));

        // Assert
        Assert.Equal("message", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   \t\r\n")]
    public void Constructor_BlankMessage_ThrowsArgumentException(string blankMessage)
    {
        // Arrange
        const double simTimeSeconds = 0.0;
        const EventCategory category = EventCategory.System;
        const EventSeverity severity = EventSeverity.Info;

        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new SimulationEvent(simTimeSeconds, category, severity, blankMessage));

        // Assert
        Assert.Equal("message", exception.ParamName);
    }
}