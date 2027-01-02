using System.Text.Json;
using BorealIceworks.Core.Sensors;
using Xunit;

namespace BorealIceworks.Tests.Sensors;

public sealed class SensorTests
{
    private sealed class RecordingObserver(Action<Sensor>? onUpdate = null) : ISensorObserver
    {
        public int Calls { get; private set; }

        public void Update(Sensor sensor)
        {
            Calls++;
            onUpdate?.Invoke(sensor);
        }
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

    [Theory]
    [InlineData("temp", 250.0, 250.0)]
    [InlineData("pressure", 100.0, 41.0)]
    [InlineData("radiation", 200.0, 10.1)]
    public void Measure_ReturnsValueFromSourceFormula(string kind, double sourceValue, double expected)
    {
        // Arrange
        SensorProperties props = DefaultProperties();
        Sensor sensor = kind switch
        {
            "temp" => new TemperatureSensor(1, "T1", () => sourceValue, 900.0, props),
            "pressure" => new PressureSensor(2, "P1", () => sourceValue, 150.0, props),
            _ => new RadiationSensor(3, "R1", () => sourceValue, 500.0, props),
        };

        // Act
        double actual = sensor.Measure();

        // Assert
        Assert.Equal(expected, actual, precision: 6);
        Assert.Equal(expected, sensor.MeasuredValue, precision: 6);
    }

    [Fact]
    public void Measure_OutOfRange_Clamps()
    {
        // Arrange
        SensorProperties props = DefaultProperties();
        var tempSensor = new TemperatureSensor(1, "T1", () => 99999.0, 900.0, props);
        var pressureSensor = new PressureSensor(2, "P1", () => -100.0, 150.0, props);

        // Act
        double tempReading = tempSensor.Measure();
        double pressureReading = pressureSensor.Measure();

        // Assert
        Assert.Equal(props.MaxTemperatureC, tempReading);
        Assert.Equal(props.BasePressureBar, pressureReading);
    }

    [Fact]
    public void Measure_NaNSource_ReturnsMaxReading()
    {
        // Arrange
        SensorProperties props = DefaultProperties();
        var sensor = new TemperatureSensor(1, "T1", () => double.NaN, 900.0, props);

        // Act
        double actual = sensor.Measure();

        // Assert
        Assert.Equal(props.MaxTemperatureC, actual);
    }

    [Theory]
    [InlineData(double.PositiveInfinity, true)]
    [InlineData(double.NegativeInfinity, false)]
    public void Measure_InfiniteSource_ClampsToBounds(double sourceValue, bool expectMax)
    {
        // Arrange
        SensorProperties props = DefaultProperties();
        var sensor = new TemperatureSensor(1, "T1", () => sourceValue, 900.0, props);
        double expected = expectMax ? props.MaxTemperatureC : props.MinTemperatureC;

        // Act
        double actual = sensor.Measure();

        // Assert
        Assert.Equal(expected, actual);
        Assert.Equal(expected, sensor.MeasuredValue);
    }

    [Fact]
    public void InjectFault_SkewsReading_RepairRestoresIt()
    {
        // Arrange
        SensorProperties props = DefaultProperties();
        var sensor = new TemperatureSensor(1, "T1", () => 300.0, 900.0, props);

        // Act
        sensor.InjectFault(120.0);
        bool isFaultyAfterInject = sensor.IsFaulty;
        double faultyReading = sensor.Measure();
        sensor.Repair();
        bool isFaultyAfterRepair = sensor.IsFaulty;
        double repairedReading = sensor.Measure();

        // Assert
        Assert.True(isFaultyAfterInject);
        Assert.Equal(420.0, faultyReading);
        Assert.False(isFaultyAfterRepair);
        Assert.Equal(300.0, repairedReading);
    }

    [Fact]
    public void Notify_NoObservers_DoesNotThrow()
    {
        // Arrange
        var sensor = new TemperatureSensor(1, "T1", () => 100.0, 900.0, DefaultProperties());

        // Act & Assert
        sensor.Notify();
    }

    [Fact]
    public void Subscribe_SameObserverTwice_NotifiesOnce()
    {
        // Arrange
        var sensor = new TemperatureSensor(1, "T1", () => 100.0, 900.0, DefaultProperties());
        var observer = new RecordingObserver();
        sensor.Subscribe(observer);
        sensor.Subscribe(observer);

        // Act
        sensor.Notify();

        // Assert
        Assert.Equal(1, observer.Calls);
    }

    [Fact]
    public void Notify_ObserverUnsubscribesDuringUpdate_DoesNotThrow()
    {
        // Arrange
        var sensor = new TemperatureSensor(1, "T1", () => 100.0, 900.0, DefaultProperties());
        RecordingObserver? self = null;
        self = new RecordingObserver(s => s.Unsubscribe(self!));
        var second = new RecordingObserver();
        sensor.Subscribe(self);
        sensor.Subscribe(second);

        // Act
        sensor.Notify();

        // Assert
        Assert.Equal(1, self.Calls);
        Assert.Equal(1, second.Calls);
    }

    [Fact]
    public void Unsubscribe_RemovedObserver_IsNotNotified()
    {
        // Arrange
        var sensor = new TemperatureSensor(1, "T1", () => 100.0, 900.0, DefaultProperties());
        var observer = new RecordingObserver();
        sensor.Subscribe(observer);
        sensor.Unsubscribe(observer);

        // Act
        sensor.Notify();

        // Assert
        Assert.Equal(0, observer.Calls);
    }

    [Fact]
    public void Parse_InvalidSensorField_ThrowsWithFieldPath()
    {
        // Arrange
        const string json = """
            {
              "sensors": {
                "maxPressureBar": -5.0
              }
            }
            """;

        // Act
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement sensors = doc.RootElement.GetProperty("sensors");
        double value = sensors.GetProperty("maxPressureBar").GetDouble();
        ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(
            () => _ = new SensorProperties(-50.0, 3000.0, 1.0, 0.4, value, 0.1, 0.05, 10000.0));

        // Assert
        Assert.Equal("maxPressureBar", ex.ParamName);
    }
}