using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Events;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Reactors;
using BorealIceworks.Core.Sensors;
using BorealIceworks.Core.Simulation;
using Xunit;

namespace BorealIceworks.Tests.Reactors;

public sealed class ControlRoomTests
{
    private sealed class FakeClock(double initialTimeSeconds = 0.0) : ISimulationClock
    {
        public double SimTimeSeconds { get; set; } = initialTimeSeconds;
    }

    private sealed class RecordingObserver : ISensorObserver
    {
        public int Calls { get; private set; }

        public void Update(Sensor sensor) => Calls++;
    }

    private static SensorProperties DefaultSensorProperties() =>
        new(
            minTemperatureC: -50.0,
            maxTemperatureC: 3000.0,
            basePressureBar: 1.0,
            pressureBarPerC: 0.4,
            maxPressureBar: 250.0,
            backgroundRadiationMicroSvPerHour: 0.1,
            radiationPerMw: 0.05,
            maxRadiationMicroSvPerHour: 10000.0);

    private static Reactor CreateReactor(string initialStateName, out FuelRod rod)
    {
        PhysicsConfig config = PhysicsConfig.Default;
        var fuel = new UraniumFuel(100.0, 0.2, "LEU", config.UraniumFuel);
        rod = new FuelRod(fuel, config.FuelRod);
        var moderator = new Moderator(ModeratorType.LightWater, config.Moderator.GetEfficiencies());
        var core = new ReactorCore([rod], [new ControlRod()], moderator, config.ReactorCore);
        core.AdjustControlRods(1.0);

        var states = new Dictionary<string, IReactorState>
        {
            [ReactorStateNames.ColdShutdown] = new ColdShutdownState(config.StartupPowerThresholdMw),
            [ReactorStateNames.NormalOperation] = new NormalOperationState(config.ShutdownPowerThresholdMw),
            [ReactorStateNames.FrozenLoop] = new FrozenLoopState(config.FrozenThawTemperatureC),
            [ReactorStateNames.OverheatingAlert] = new OverheatingAlertState(config.OverheatClearTemperatureC),
            [ReactorStateNames.ScramEmergency] = new ScramEmergencyState(config.ScramRecoveryTemperatureC),
        };

        return new Reactor(core, states, initialStateName, new SimulationEventLog(), new FakeClock());
    }

    private static (ControlRoom ControlRoom, TemperatureSensor CoreSensor, TemperatureSensor SecondarySensor)
        CreateControlRoom(
            Reactor reactor,
            Func<double> coreSource,
            Func<double> secondarySource,
            IEnumerable<Sensor>? additionalSensors = null,
            IEnumerable<ISensorObserver>? observers = null)
    {
        SensorProperties sensorProperties = DefaultSensorProperties();
        ControlRoomProperties roomProperties = PhysicsConfig.Default.ControlRoom;

        var coreSensor = new TemperatureSensor(
            1,
            "CoreTemp",
            coreSource,
            roomProperties.OverheatEntryTemperatureC,
            sensorProperties);

        var secondarySensor = new TemperatureSensor(
            2,
            "SecondaryTemp",
            secondarySource,
            roomProperties.FrozenEntryTemperatureC,
            sensorProperties);

        var controlRoom = new ControlRoom(
            reactor,
            coreSensor,
            secondarySensor,
            additionalSensors ?? [],
            observers ?? [],
            roomProperties);

        return (controlRoom, coreSensor, secondarySensor);
    }

    [Fact]
    public void Step_HotCore_RequestsOverheating()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out _);
        (ControlRoom controlRoom, _, _) = CreateControlRoom(reactor, () => 400.0, () => 20.0);

        // Act
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Same(reactor.GetState(ReactorStateNames.OverheatingAlert), reactor.PendingState);
    }

    [Fact]
    public void Step_ColdSecondaryLoop_RequestsFrozenLoop()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out _);
        double secondaryTempC = 0.0;
        (ControlRoom controlRoom, _, _) = CreateControlRoom(reactor, () => 200.0, () => secondaryTempC);

        // Act
        controlRoom.StepControlSystems(1.0);
        IReactorState? pendingAtZero = reactor.PendingState;
        secondaryTempC = -0.1;
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Null(pendingAtZero);
        Assert.Same(reactor.GetState(ReactorStateNames.FrozenLoop), reactor.PendingState);
    }

    [Fact]
    public void Step_ColdShutdownRejects_RequestsAgainLaterWhenAccepted()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.ColdShutdown, out FuelRod rod);
        reactor.Core.AdjustControlRods(0.0);
        rod.Heat(200.0, 10.0);
        (ControlRoom controlRoom, _, _) = CreateControlRoom(reactor, () => reactor.Core.CoreTemperatureC, () => 20.0);

        // Act
        controlRoom.StepControlSystems(1.0);
        IReactorState? pendingWhileColdShutdown = reactor.PendingState;

        reactor.UpdateTick(new ReactorContext(1.0, -10.0, 0.0, 20.0));
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Null(pendingWhileColdShutdown);
        Assert.Same(reactor.GetState(ReactorStateNames.NormalOperation), reactor.CurrentState);
        Assert.Same(reactor.GetState(ReactorStateNames.OverheatingAlert), reactor.PendingState);
    }

    [Fact]
    public void Step_BothConditions_OverheatingWins()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out _);
        (ControlRoom controlRoom, _, _) = CreateControlRoom(reactor, () => 450.0, () => -5.0);

        // Act
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Same(reactor.GetState(ReactorStateNames.OverheatingAlert), reactor.PendingState);
    }

    [Fact]
    public void Step_FrozenLostToOverheating_IsRequestedAfterRecovery()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out FuelRod rod);
        rod.Heat(215.0, 10.0);
        double secondaryTempC = -5.0;
        (ControlRoom controlRoom, _, _) = CreateControlRoom(
            reactor,
            () => reactor.Core.CoreTemperatureC,
            () => secondaryTempC);

        // Act
        controlRoom.StepControlSystems(1.0);
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);
        IReactorState? pendingDuringOverheat = reactor.PendingState;

        reactor.Core.Cool(750.0, 1.0);
        reactor.UpdateTick(new ReactorContext(1.0, -10.0, 0.0, secondaryTempC));
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Null(pendingDuringOverheat);
        Assert.Same(reactor.GetState(ReactorStateNames.NormalOperation), reactor.CurrentState);
        Assert.Same(reactor.GetState(ReactorStateNames.FrozenLoop), reactor.PendingState);
    }

    [Fact]
    public void Step_FrozenPreemptedByOverheating_IsRequestedAgain()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out FuelRod rod);
        double secondaryTempC = -5.0;
        (ControlRoom controlRoom, _, _) = CreateControlRoom(
            reactor,
            () => reactor.Core.CoreTemperatureC,
            () => secondaryTempC);

        // Act
        controlRoom.StepControlSystems(1.0);
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);
        IReactorState stateBeforePreemption = reactor.CurrentState;

        rod.Heat(215.0, 10.0);
        controlRoom.StepControlSystems(1.0);
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);
        IReactorState? pendingDuringOverheat = reactor.PendingState;

        reactor.Core.Cool(750.0, 1.0);
        reactor.UpdateTick(new ReactorContext(1.0, -10.0, 0.0, secondaryTempC));
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Same(reactor.GetState(ReactorStateNames.FrozenLoop), stateBeforePreemption);
        Assert.Null(pendingDuringOverheat);
        Assert.Same(reactor.GetState(ReactorStateNames.NormalOperation), reactor.CurrentState);
        Assert.Same(reactor.GetState(ReactorStateNames.FrozenLoop), reactor.PendingState);
    }

    [Fact]
    public void Step_FrozenPreemptedByScram_IsRequestedAfterRecovery()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out _);
        double secondaryTempC = -5.0;
        (ControlRoom controlRoom, _, _) = CreateControlRoom(
            reactor,
            () => reactor.Core.CoreTemperatureC,
            () => secondaryTempC);

        // Act
        controlRoom.StepControlSystems(1.0);
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);
        IReactorState stateBeforeScram = reactor.CurrentState;

        reactor.TriggerScram();
        controlRoom.StepControlSystems(1.0);
        IReactorState? pendingDuringScram = reactor.PendingState;

        reactor.UpdateTick(new ReactorContext(1.0, -10.0, 0.0, secondaryTempC));
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);
        IReactorState? pendingDuringColdShutdown = reactor.PendingState;

        reactor.Core.AdjustControlRods(0.0);
        reactor.UpdateTick(new ReactorContext(1.0, -10.0, 0.0, secondaryTempC));
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Same(reactor.GetState(ReactorStateNames.FrozenLoop), stateBeforeScram);
        Assert.Null(pendingDuringScram);
        Assert.Null(pendingDuringColdShutdown);
        Assert.Same(reactor.GetState(ReactorStateNames.NormalOperation), reactor.CurrentState);
        Assert.Same(reactor.GetState(ReactorStateNames.FrozenLoop), reactor.PendingState);
    }

    [Fact]
    public void Step_FaultySensorAfterStateExit_DoesNotFlap()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out FuelRod rod);
        rod.Heat(115.0, 10.0);
        (ControlRoom controlRoom, TemperatureSensor coreSensor, _) = CreateControlRoom(
            reactor,
            () => reactor.Core.CoreTemperatureC,
            () => 20.0);
        coreSensor.InjectFault(200.0);

        // Act
        controlRoom.StepControlSystems(1.0);
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);

        reactor.UpdateTick(new ReactorContext(1.0, -10.0, 0.0, 20.0));
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Same(reactor.GetState(ReactorStateNames.NormalOperation), reactor.CurrentState);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void Step_ConditionClearedAndReturns_RequestsAgain()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out FuelRod rod);
        rod.Heat(215.0, 10.0);
        (ControlRoom controlRoom, _, _) = CreateControlRoom(
            reactor,
            () => reactor.Core.CoreTemperatureC,
            () => 20.0);

        // Act
        controlRoom.StepControlSystems(1.0);
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);

        reactor.Core.Cool(750.0, 1.0);
        reactor.UpdateTick(new ReactorContext(1.0, -10.0, 0.0, 20.0));
        reactor.ApplyPendingState();
        controlRoom.StepControlSystems(1.0);
        IReactorState? pendingAfterClear = reactor.PendingState;

        rod.Heat(600.0, 1.0);
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Null(pendingAfterClear);
        Assert.Same(reactor.GetState(ReactorStateNames.OverheatingAlert), reactor.PendingState);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.5)]
    [InlineData(-10.0)]
    public void Step_NonPositiveDt_MeasuresNothing(double nonPositiveDt)
    {
        // Arrange
        int coreReads = 0;
        int secondaryReads = 0;
        var observer = new RecordingObserver();
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out _);
        (ControlRoom controlRoom, _, _) = CreateControlRoom(
            reactor,
            () =>
            {
                coreReads++;
                return 500.0;
            },
            () =>
            {
                secondaryReads++;
                return -10.0;
            },
            observers: [observer]);

        // Act
        controlRoom.StepControlSystems(nonPositiveDt);

        // Assert
        Assert.Equal(0, coreReads);
        Assert.Equal(0, secondaryReads);
        Assert.Equal(0, observer.Calls);
        Assert.Null(reactor.PendingState);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Step_NonFiniteDt_ThrowsArgumentOutOfRangeException(double invalidDt)
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out _);
        (ControlRoom controlRoom, _, _) = CreateControlRoom(reactor, () => 200.0, () => 20.0);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => controlRoom.StepControlSystems(invalidDt));
    }

    [Fact]
    public void GetSensors_CannotBeCastToList()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out _);
        var pressureSensor = new PressureSensor(3, "PrimaryPressure", () => 200.0, 150.0, DefaultSensorProperties());
        (ControlRoom controlRoom, TemperatureSensor coreSensor, TemperatureSensor secondarySensor) =
            CreateControlRoom(reactor, () => 200.0, () => 20.0, additionalSensors: [pressureSensor]);

        // Act
        IReadOnlyList<Sensor> sensors = controlRoom.GetSensors();

        // Assert
        Assert.False(sensors is List<Sensor>);
        Assert.Throws<InvalidCastException>(() => _ = (List<Sensor>)sensors);
        Assert.Equal([coreSensor, secondarySensor, pressureSensor], sensors);
    }

    [Fact]
    public void Constructor_SubscribesObserversAndCopiesCollections()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out _);
        var observer = new RecordingObserver();
        var extraSensor = new PressureSensor(3, "PrimaryPressure", () => 100.0, 150.0, DefaultSensorProperties());
        var additionalSensors = new List<Sensor> { extraSensor };
        var observers = new List<ISensorObserver> { observer };
        (ControlRoom controlRoom, _, _) = CreateControlRoom(
            reactor,
            () => 200.0,
            () => 20.0,
            additionalSensors: additionalSensors,
            observers: observers);

        additionalSensors.Clear();
        observers.Clear();

        // Act
        controlRoom.StepControlSystems(1.0);

        // Assert
        Assert.Equal(3, controlRoom.GetSensors().Count);
        Assert.Equal(3, observer.Calls);
    }

    [Fact]
    public void Constructor_NullArgumentsOrElements_ThrowArgumentNullException()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, out _);
        SensorProperties sensorProps = DefaultSensorProperties();
        ControlRoomProperties roomProps = PhysicsConfig.Default.ControlRoom;
        var coreSensor = new TemperatureSensor(1, "CoreTemp", () => 200.0, 400.0, sensorProps);
        var secondarySensor = new TemperatureSensor(2, "SecondaryTemp", () => 20.0, 0.0, sensorProps);
        var observer = new RecordingObserver();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new ControlRoom(null!, coreSensor, secondarySensor, [], [observer], roomProps));
        Assert.Throws<ArgumentNullException>(() => new ControlRoom(reactor, null!, secondarySensor, [], [observer], roomProps));
        Assert.Throws<ArgumentNullException>(() => new ControlRoom(reactor, coreSensor, null!, [], [observer], roomProps));
        Assert.Throws<ArgumentNullException>(() => new ControlRoom(reactor, coreSensor, secondarySensor, null!, [observer], roomProps));
        Assert.Throws<ArgumentNullException>(() => new ControlRoom(reactor, coreSensor, secondarySensor, [], null!, roomProps));
        Assert.Throws<ArgumentNullException>(() => new ControlRoom(reactor, coreSensor, secondarySensor, [], [observer], null!));
        Assert.Throws<ArgumentNullException>(() => new ControlRoom(reactor, coreSensor, secondarySensor, [null!], [observer], roomProps));
        Assert.Throws<ArgumentNullException>(() => new ControlRoom(reactor, coreSensor, secondarySensor, [], [null!], roomProps));
    }
}