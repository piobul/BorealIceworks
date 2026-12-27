using BorealIceworks.Core.Events;
using Xunit;

namespace BorealIceworks.Tests.Events;

public sealed class SimulationEventLogTests
{
    [Fact]
    public void Events_NewLog_IsEmpty()
    {
        // Arrange
        var log = new SimulationEventLog();

        // Act
        IReadOnlyList<SimulationEvent> events = log.Events;

        // Assert
        Assert.Empty(events);
    }

    [Fact]
    public void Record_MultipleEvents_PreservesChronologicalOrder()
    {
        // Arrange
        var log = new SimulationEventLog();
        var first = new SimulationEvent(0.0, EventCategory.System, EventSeverity.Info, "Simulation started.");
        var second = new SimulationEvent(1.5, EventCategory.Command, EventSeverity.Info, "Control rods adjusted.");
        var third = new SimulationEvent(10.0, EventCategory.Alarm, EventSeverity.Warning, "Core temperature high.");
        SimulationEvent[] expected = [first, second, third];

        // Act
        log.Record(first);
        log.Record(second);
        log.Record(third);

        // Assert
        Assert.Equal(expected, log.Events);
    }

    [Fact]
    public void Record_SameSimTime_KeepsInsertionOrder()
    {
        // Arrange
        var log = new SimulationEventLog();
        var first = new SimulationEvent(5.0, EventCategory.Command, EventSeverity.Info, "SCRAM issued.");
        var second = new SimulationEvent(5.0, EventCategory.StateChange, EventSeverity.Critical, "Entered SCRAM state.");
        var third = new SimulationEvent(5.0, EventCategory.Alarm, EventSeverity.Critical, "SCRAM alarm raised.");
        SimulationEvent[] expected = [first, second, third];

        // Act
        log.Record(first);
        log.Record(second);
        log.Record(third);

        // Assert
        Assert.Equal(expected, log.Events);
    }

    [Fact]
    public void Record_EarlierSimTime_ThrowsArgumentExceptionAndLeavesLogUnchanged()
    {
        // Arrange
        var log = new SimulationEventLog();
        var first = new SimulationEvent(1.0, EventCategory.System, EventSeverity.Info, "Step 1.");
        var second = new SimulationEvent(5.0, EventCategory.Navigation, EventSeverity.Info, "Reached sector.");
        var earlier = new SimulationEvent(4.9, EventCategory.Alarm, EventSeverity.Warning, "Out-of-order event.");
        log.Record(first);
        log.Record(second);
        SimulationEvent[] expected = [first, second];

        // Act
        var exception = Assert.Throws<ArgumentException>(() => log.Record(earlier));

        // Assert
        Assert.Equal("e", exception.ParamName);
        Assert.Equal(expected, log.Events);
    }

    [Fact]
    public void Record_Null_ThrowsArgumentNullException()
    {
        // Arrange
        var log = new SimulationEventLog();

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => log.Record(null!));

        // Assert
        Assert.Equal("e", exception.ParamName);
    }

    [Fact]
    public void Events_ReturnedCollection_IsNotMutableList()
    {
        // Arrange
        var log = new SimulationEventLog();
        var existingEvent = new SimulationEvent(1.0, EventCategory.System, EventSeverity.Info, "Recorded.");
        var extraEvent = new SimulationEvent(2.0, EventCategory.System, EventSeverity.Info, "Unauthorized add.");
        log.Record(existingEvent);

        // Act
        IReadOnlyList<SimulationEvent> events = log.Events;

        // Assert
        Assert.IsNotAssignableFrom<List<SimulationEvent>>(events);
        var collection = Assert.IsAssignableFrom<ICollection<SimulationEvent>>(events);
        Assert.True(collection.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => collection.Add(extraEvent));
    }
}