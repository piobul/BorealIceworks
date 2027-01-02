using BorealIceworks.Core.Events;
using BorealIceworks.Core.Sensors;
using BorealIceworks.Core.Simulation;
using Xunit;

namespace BorealIceworks.Tests.Sensors;

public sealed class SensorObserverTests
{
    private sealed class FakeClock(double initialTimeSeconds = 0.0) : ISimulationClock
    {
        public double SimTimeSeconds { get; set; } = initialTimeSeconds;
    }

    private static SensorProperties DefaultProperties() =>
        new(
            minTemperatureC: -50.0,
            maxTemperatureC: 3000.0,
            basePressureBar: 1.0,
            pressureBarPerC: 0.4,
            maxPressureBar: 250.0,
            backgroundRadiationMicroSvPerHour: 0.1,
            radiationPerMw: 0.05,
            maxRadiationMicroSvPerHour: 10000.0);

    [Fact]
    public void Update_ThresholdEntered_LogsOnce()
    {
        // Arrange
        var log = new SimulationEventLog();
        var clock = new FakeClock(10.0);
        var alarmSystem = new AlarmSystem(log, clock);
        double tempC = 400.0;
        var sensor = new TemperatureSensor(1, "CoreTemp", () => tempC, 400.0, DefaultProperties());
        sensor.Subscribe(alarmSystem);

        // Act
        sensor.Measure();
        sensor.Notify();

        // Assert
        SimulationEvent entry = Assert.Single(log.Events);
        Assert.Equal(10.0, entry.SimTimeSeconds);
        Assert.Equal(EventCategory.Alarm, entry.Category);
        Assert.Equal(EventSeverity.Warning, entry.Severity);
        Assert.Contains("CoreTemp", entry.Message, StringComparison.Ordinal);
        Assert.Contains("1", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Update_StaysAboveThreshold_LogsNothingMore()
    {
        // Arrange
        var log = new SimulationEventLog();
        var clock = new FakeClock(10.0);
        var alarmSystem = new AlarmSystem(log, clock);
        double tempC = 450.0;
        var sensor = new TemperatureSensor(1, "CoreTemp", () => tempC, 400.0, DefaultProperties());
        sensor.Subscribe(alarmSystem);

        // Act
        sensor.Measure();
        sensor.Notify();
        clock.SimTimeSeconds = 11.0;
        tempC = 500.0;
        sensor.Measure();
        sensor.Notify();
        clock.SimTimeSeconds = 12.0;
        tempC = 400.0;
        sensor.Measure();
        sensor.Notify();

        // Assert
        SimulationEvent entry = Assert.Single(log.Events);
        Assert.Equal(10.0, entry.SimTimeSeconds);
        Assert.Equal(EventSeverity.Warning, entry.Severity);
    }

    [Fact]
    public void Update_ThresholdCleared_LogsOnce()
    {
        // Arrange
        var log = new SimulationEventLog();
        var clock = new FakeClock(10.0);
        var alarmSystem = new AlarmSystem(log, clock);
        double tempC = 450.0;
        var sensor = new TemperatureSensor(1, "CoreTemp", () => tempC, 400.0, DefaultProperties());
        sensor.Subscribe(alarmSystem);

        // Act
        sensor.Measure();
        sensor.Notify();
        clock.SimTimeSeconds = 20.0;
        tempC = 399.5;
        sensor.Measure();
        sensor.Notify();
        clock.SimTimeSeconds = 21.0;
        tempC = 350.0;
        sensor.Measure();
        sensor.Notify();

        // Assert
        Assert.Equal(2, log.Events.Count);
        Assert.Equal(EventCategory.Alarm, log.Events[0].Category);
        Assert.Equal(EventSeverity.Warning, log.Events[0].Severity);
        Assert.Equal(10.0, log.Events[0].SimTimeSeconds);
        Assert.Equal(EventCategory.Alarm, log.Events[1].Category);
        Assert.Equal(EventSeverity.Info, log.Events[1].Severity);
        Assert.Equal(20.0, log.Events[1].SimTimeSeconds);
        Assert.Contains("CoreTemp", log.Events[1].Message, StringComparison.Ordinal);
        Assert.Contains("1", log.Events[1].Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Update_BelowThresholdFromStart_LogsNothing()
    {
        // Arrange
        var log = new SimulationEventLog();
        var clock = new FakeClock(1.0);
        var alarmSystem = new AlarmSystem(log, clock);
        var blackBoxLogger = new BlackBoxLogger(log, clock);
        double tempC = 399.9;
        var sensor = new TemperatureSensor(1, "CoreTemp", () => tempC, 400.0, DefaultProperties());
        sensor.Subscribe(alarmSystem);
        sensor.Subscribe(blackBoxLogger);

        // Act
        sensor.Measure();
        sensor.Notify();
        clock.SimTimeSeconds = 2.0;
        tempC = 250.0;
        sensor.Measure();
        sensor.Notify();

        // Assert
        Assert.Empty(log.Events);
    }

    [Fact]
    public void Update_ReentersThreshold_LogsAgain()
    {
        // Arrange
        var log = new SimulationEventLog();
        var clock = new FakeClock(1.0);
        var alarmSystem = new AlarmSystem(log, clock);
        double tempC = 410.0;
        var sensor = new TemperatureSensor(1, "CoreTemp", () => tempC, 400.0, DefaultProperties());
        sensor.Subscribe(alarmSystem);

        // Act
        sensor.Measure();
        sensor.Notify();
        clock.SimTimeSeconds = 2.0;
        tempC = 350.0;
        sensor.Measure();
        sensor.Notify();
        clock.SimTimeSeconds = 3.0;
        tempC = 420.0;
        sensor.Measure();
        sensor.Notify();

        // Assert
        Assert.Equal(3, log.Events.Count);
        Assert.Equal([EventSeverity.Warning, EventSeverity.Info, EventSeverity.Warning], log.Events.Select(e => e.Severity));
        Assert.Equal([1.0, 2.0, 3.0], log.Events.Select(e => e.SimTimeSeconds));
    }

    [Fact]
    public void Update_TwoSensors_TracksEdgesIndependently()
    {
        // Arrange
        var log = new SimulationEventLog();
        var clock = new FakeClock(1.0);
        var alarmSystem = new AlarmSystem(log, clock);
        double coreTempC = 450.0;
        double loopTempC = 50.0;
        var coreSensor = new TemperatureSensor(1, "CoreTemp", () => coreTempC, 400.0, DefaultProperties());
        var loopSensor = new TemperatureSensor(2, "SecondaryTemp", () => loopTempC, 100.0, DefaultProperties());
        coreSensor.Subscribe(alarmSystem);
        loopSensor.Subscribe(alarmSystem);

        // Act
        coreSensor.Measure();
        coreSensor.Notify();
        loopSensor.Measure();
        loopSensor.Notify();

        clock.SimTimeSeconds = 2.0;
        coreTempC = 460.0;
        loopTempC = 120.0;
        coreSensor.Measure();
        coreSensor.Notify();
        loopSensor.Measure();
        loopSensor.Notify();

        clock.SimTimeSeconds = 3.0;
        coreTempC = 300.0;
        loopTempC = 110.0;
        coreSensor.Measure();
        coreSensor.Notify();
        loopSensor.Measure();
        loopSensor.Notify();

        // Assert
        Assert.Equal(3, log.Events.Count);
        Assert.Contains("CoreTemp", log.Events[0].Message, StringComparison.Ordinal);
        Assert.Contains("1", log.Events[0].Message, StringComparison.Ordinal);
        Assert.Equal(EventSeverity.Warning, log.Events[0].Severity);
        Assert.Contains("SecondaryTemp", log.Events[1].Message, StringComparison.Ordinal);
        Assert.Contains("2", log.Events[1].Message, StringComparison.Ordinal);
        Assert.Equal(EventSeverity.Warning, log.Events[1].Severity);
        Assert.Contains("CoreTemp", log.Events[2].Message, StringComparison.Ordinal);
        Assert.Contains("1", log.Events[2].Message, StringComparison.Ordinal);
        Assert.Equal(EventSeverity.Info, log.Events[2].Severity);
    }

    [Fact]
    public void Update_BothObservers_ProduceAlarmAndSystemEntries()
    {
        // Arrange
        var log = new SimulationEventLog();
        var clock = new FakeClock(5.0);
        var alarmSystem = new AlarmSystem(log, clock);
        var blackBoxLogger = new BlackBoxLogger(log, clock);
        double tempC = 405.5;
        var sensor = new TemperatureSensor(7, "CoreTemp", () => tempC, 400.25, DefaultProperties());
        sensor.Subscribe(alarmSystem);
        sensor.Subscribe(blackBoxLogger);

        // Act
        sensor.Measure();
        sensor.Notify();
        clock.SimTimeSeconds = 8.0;
        tempC = 350.75;
        sensor.Measure();
        sensor.Notify();

        // Assert
        Assert.Equal(4, log.Events.Count);

        SimulationEvent enteredAlarm = Assert.Single(log.Events, e => e.SimTimeSeconds == 5.0 && e.Category == EventCategory.Alarm);
        Assert.Equal(EventSeverity.Warning, enteredAlarm.Severity);
        Assert.Contains("CoreTemp", enteredAlarm.Message, StringComparison.Ordinal);
        Assert.Contains("7", enteredAlarm.Message, StringComparison.Ordinal);

        SimulationEvent enteredSystem = Assert.Single(log.Events, e => e.SimTimeSeconds == 5.0 && e.Category == EventCategory.System);
        Assert.Equal(EventSeverity.Info, enteredSystem.Severity);
        Assert.Contains("CoreTemp", enteredSystem.Message, StringComparison.Ordinal);
        Assert.Contains("7", enteredSystem.Message, StringComparison.Ordinal);
        Assert.Contains("405.5", enteredSystem.Message, StringComparison.Ordinal);
        Assert.Contains("400.25", enteredSystem.Message, StringComparison.Ordinal);

        SimulationEvent clearedAlarm = Assert.Single(log.Events, e => e.SimTimeSeconds == 8.0 && e.Category == EventCategory.Alarm);
        Assert.Equal(EventSeverity.Info, clearedAlarm.Severity);
        Assert.Contains("CoreTemp", clearedAlarm.Message, StringComparison.Ordinal);
        Assert.Contains("7", clearedAlarm.Message, StringComparison.Ordinal);

        SimulationEvent clearedSystem = Assert.Single(log.Events, e => e.SimTimeSeconds == 8.0 && e.Category == EventCategory.System);
        Assert.Equal(EventSeverity.Info, clearedSystem.Severity);
        Assert.Contains("CoreTemp", clearedSystem.Message, StringComparison.Ordinal);
        Assert.Contains("7", clearedSystem.Message, StringComparison.Ordinal);
        Assert.Contains("350.75", clearedSystem.Message, StringComparison.Ordinal);
        Assert.Contains("400.25", clearedSystem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Observers_NullArguments_ThrowArgumentNullException()
    {
        // Arrange
        var log = new SimulationEventLog();
        var clock = new FakeClock();
        var alarmSystem = new AlarmSystem(log, clock);
        var blackBoxLogger = new BlackBoxLogger(log, clock);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => _ = new AlarmSystem(null!, clock));
        Assert.Throws<ArgumentNullException>(() => _ = new AlarmSystem(log, null!));
        Assert.Throws<ArgumentNullException>(() => _ = new BlackBoxLogger(null!, clock));
        Assert.Throws<ArgumentNullException>(() => _ = new BlackBoxLogger(log, null!));
        Assert.Throws<ArgumentNullException>(() => alarmSystem.Update(null!));
        Assert.Throws<ArgumentNullException>(() => blackBoxLogger.Update(null!));
    }
}