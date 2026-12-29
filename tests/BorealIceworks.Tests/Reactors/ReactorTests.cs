using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Events;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Reactors;
using BorealIceworks.Core.Simulation;
using Xunit;

namespace BorealIceworks.Tests.Reactors;

public sealed class ReactorTests
{
    private sealed class FakeClock : ISimulationClock
    {
        public double SimTimeSeconds { get; set; }
    }

    private sealed class RecordingEventLog : ISimulationEventLog
    {
        private readonly List<SimulationEvent> _events = [];

        public IReadOnlyList<SimulationEvent> Events => _events.AsReadOnly();

        public void Record(SimulationEvent e) => _events.Add(e);
    }

    private sealed class StubReactorState : IReactorState
    {
        private readonly string _name;
        private readonly Func<IReactorState, bool> _acceptsTransition;
        private readonly bool _canAdjustRods;

        public StubReactorState(
            string name,
            int safetyPriority,
            Func<IReactorState, bool>? acceptsTransition = null,
            bool canAdjustRods = true)
        {
            _name = name;
            SafetyPriority = safetyPriority;
            _acceptsTransition = acceptsTransition ?? (_ => true);
            _canAdjustRods = canAdjustRods;
        }

        public int SafetyPriority { get; }

        public bool AcceptsTransitionTo(IReactorState target) => _acceptsTransition(target);

        public void UpdatePhysics(Reactor reactor, ReactorContext context)
        {
        }

        public bool CanAdjustControlRods() => _canAdjustRods;

        public bool CanFlowSecondaryLoop() => true;

        public string GetStateName() => _name;
    }

    private static FuelRod CreateFuelRod(double massKg = 100.0, double enrichment = 0.2)
    {
        var fuel = new UraniumFuel(massKg, enrichment, "LEU", PhysicsConfig.Default.UraniumFuel);
        return new FuelRod(fuel, PhysicsConfig.Default.FuelRod);
    }

    private static ReactorCore CreateCore(
        ModeratorType moderatorType = ModeratorType.LightWater,
        params FuelRod[] fuelRods)
    {
        FuelRod[] rods = fuelRods.Length > 0 ? fuelRods : [CreateFuelRod()];
        var moderator = new Moderator(moderatorType, PhysicsConfig.Default.Moderator.GetEfficiencies());
        return new ReactorCore(rods, [new ControlRod()], moderator, PhysicsConfig.Default.ReactorCore);
    }

    private static Dictionary<string, IReactorState> CreateStateMap(
        IReactorState? cold = null,
        IReactorState? normal = null,
        IReactorState? overheat = null,
        IReactorState? frozen = null,
        IReactorState? scram = null)
    {
        return new Dictionary<string, IReactorState>
        {
            [ReactorStateNames.ColdShutdown] = cold ?? new StubReactorState(ReactorStateNames.ColdShutdown, 0),
            [ReactorStateNames.NormalOperation] = normal ?? new StubReactorState(ReactorStateNames.NormalOperation, 1),
            [ReactorStateNames.FrozenLoop] = frozen ?? new StubReactorState(ReactorStateNames.FrozenLoop, 2),
            [ReactorStateNames.OverheatingAlert] = overheat ?? new StubReactorState(ReactorStateNames.OverheatingAlert, 3),
            [ReactorStateNames.ScramEmergency] = scram ?? new StubReactorState(
                ReactorStateNames.ScramEmergency,
                4,
                canAdjustRods: false),
        };
    }

    private static Reactor CreateReactor(
        string initialStateName,
        ReactorCore? core = null,
        Dictionary<string, IReactorState>? states = null,
        RecordingEventLog? eventLog = null,
        FakeClock? clock = null)
    {
        return new Reactor(
            core ?? CreateCore(),
            states ?? CreateStateMap(),
            initialStateName,
            eventLog ?? new RecordingEventLog(),
            clock ?? new FakeClock());
    }

    [Fact]
    public void SetState_RejectedTarget_ReturnsFalseAndKeepsPendingEmpty()
    {
        // Arrange
        var states = CreateStateMap(
            cold: new StubReactorState(ReactorStateNames.ColdShutdown, 0, _ => false));
        Reactor reactor = CreateReactor(ReactorStateNames.ColdShutdown, states: states);

        // Act
        bool accepted = reactor.SetState(states[ReactorStateNames.NormalOperation]);

        // Assert
        Assert.False(accepted);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void SetState_Rejected_LogsNothing()
    {
        // Arrange
        var log = new RecordingEventLog();
        var states = CreateStateMap(
            cold: new StubReactorState(ReactorStateNames.ColdShutdown, 0, _ => false));
        Reactor reactor = CreateReactor(ReactorStateNames.ColdShutdown, states: states, eventLog: log);

        // Act
        bool accepted = reactor.SetState(states[ReactorStateNames.NormalOperation]);

        // Assert
        Assert.False(accepted);
        Assert.Empty(log.Events);
    }

    [Fact]
    public void SetState_CurrentState_ReturnsTrueAndStoresNothing()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation);

        // Act
        bool accepted = reactor.SetState(reactor.CurrentState);

        // Assert
        Assert.True(accepted);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void SetState_HigherPriority_ReplacesPending()
    {
        // Arrange
        Dictionary<string, IReactorState> states = CreateStateMap();
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, states: states);
        reactor.SetState(states[ReactorStateNames.FrozenLoop]);

        // Act
        bool accepted = reactor.SetState(states[ReactorStateNames.OverheatingAlert]);

        // Assert
        Assert.True(accepted);
        Assert.Same(states[ReactorStateNames.OverheatingAlert], reactor.PendingState);
    }

    [Fact]
    public void SetState_EqualPriority_KeepsEarlierRequest()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation);
        var first = new StubReactorState("FirstEqual", 2);
        var second = new StubReactorState("SecondEqual", 2);
        reactor.SetState(first);

        // Act
        bool accepted = reactor.SetState(second);

        // Assert
        Assert.True(accepted);
        Assert.Same(first, reactor.PendingState);
    }

    [Fact]
    public void ApplyPendingState_NoLongerAccepted_DiscardsRequest()
    {
        // Arrange
        bool allowTransition = true;
        var states = CreateStateMap(
            normal: new StubReactorState(ReactorStateNames.NormalOperation, 1, _ => allowTransition));
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, states: states);
        reactor.SetState(states[ReactorStateNames.OverheatingAlert]);
        allowTransition = false;

        // Act
        reactor.ApplyPendingState();

        // Assert
        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.CurrentState);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void ApplyPendingState_Discarded_LogsNothing()
    {
        // Arrange
        var log = new RecordingEventLog();
        bool allowTransition = true;
        var states = CreateStateMap(
            normal: new StubReactorState(ReactorStateNames.NormalOperation, 1, _ => allowTransition));
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, states: states, eventLog: log);
        reactor.SetState(states[ReactorStateNames.OverheatingAlert]);
        allowTransition = false;

        // Act
        reactor.ApplyPendingState();

        // Assert
        Assert.Empty(log.Events);
    }

    [Fact]
    public void ApplyPendingState_Applied_LogsExactlyOnceWithClockTime()
    {
        // Arrange
        var log = new RecordingEventLog();
        var clock = new FakeClock { SimTimeSeconds = 42.5 };
        Dictionary<string, IReactorState> states = CreateStateMap();
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, states: states, eventLog: log, clock: clock);
        reactor.SetState(states[ReactorStateNames.OverheatingAlert]);

        // Act
        reactor.ApplyPendingState();

        // Assert
        SimulationEvent evt = Assert.Single(log.Events);
        Assert.Equal(42.5, evt.SimTimeSeconds);
        Assert.Equal(EventCategory.StateChange, evt.Category);
        Assert.Equal(EventSeverity.Info, evt.Severity);
        Assert.Contains(ReactorStateNames.NormalOperation, evt.Message);
        Assert.Contains(ReactorStateNames.OverheatingAlert, evt.Message);
    }

    [Fact]
    public void ApplyPendingState_PendingSensorRequestThenScram_EndsInScramWithEmptyPending()
    {
        // Arrange
        Dictionary<string, IReactorState> states = CreateStateMap();
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, states: states);
        reactor.SetState(states[ReactorStateNames.OverheatingAlert]);

        // Act
        reactor.TriggerScram();
        reactor.ApplyPendingState();

        // Assert
        Assert.Same(states[ReactorStateNames.ScramEmergency], reactor.CurrentState);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void TriggerScram_WithPendingRequest_SwitchesAndClearsPending()
    {
        // Arrange
        Dictionary<string, IReactorState> states = CreateStateMap();
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, states: states);
        reactor.SetState(states[ReactorStateNames.OverheatingAlert]);

        // Act
        reactor.TriggerScram();

        // Assert
        Assert.Same(states[ReactorStateNames.ScramEmergency], reactor.CurrentState);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void TriggerScram_AlreadyInScram_DoesNothing()
    {
        // Arrange
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency);
        IReactorState initialState = reactor.CurrentState;

        // Act
        reactor.TriggerScram();

        // Assert
        Assert.Same(initialState, reactor.CurrentState);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void TriggerScram_LogsCriticalOnce_EvenWhenCalledTwice()
    {
        // Arrange
        var log = new RecordingEventLog();
        var clock = new FakeClock { SimTimeSeconds = 12.0 };
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, eventLog: log, clock: clock);

        // Act
        reactor.TriggerScram();
        reactor.TriggerScram();

        // Assert
        SimulationEvent evt = Assert.Single(log.Events);
        Assert.Equal(12.0, evt.SimTimeSeconds);
        Assert.Equal(EventCategory.StateChange, evt.Category);
        Assert.Equal(EventSeverity.Critical, evt.Severity);
        Assert.Contains("operator", evt.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AdjustControlRods_InScram_ReturnsFalseAndKeepsRods()
    {
        // Arrange
        ReactorCore core = CreateCore();
        core.AdjustControlRods(1.0);
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency, core: core);

        // Act
        bool adjusted = reactor.AdjustControlRods(0.0);

        // Assert
        Assert.False(adjusted);
        Assert.All(core.ControlRods, rod => Assert.Equal(1.0, rod.InsertionRatio));
    }

    [Fact]
    public void AdjustControlRods_InNormalOperation_ReturnsTrueAndMovesRods()
    {
        // Arrange
        ReactorCore core = CreateCore();
        core.AdjustControlRods(1.0);
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, core: core);

        // Act
        bool adjusted = reactor.AdjustControlRods(0.25);

        // Assert
        Assert.True(adjusted);
        Assert.All(core.ControlRods, rod => Assert.Equal(0.25, rod.InsertionRatio));
    }

    [Fact]
    public void UpdateTick_NegativeDt_ChangesNoPhysics()
    {
        // Arrange
        FuelRod rod = CreateFuelRod();
        ReactorCore core = CreateCore(fuelRods: rod);
        core.AdjustControlRods(0.0);
        double tempBefore = core.CoreTemperatureC;
        double massBefore = rod.Fuel.MassKg;
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, core: core);
        var context = new ReactorContext(-1.0, -10.0, 0.0, 20.0);

        // Act
        reactor.UpdateTick(context);

        // Assert
        Assert.Equal(tempBefore, core.CoreTemperatureC);
        Assert.Equal(massBefore, rod.Fuel.MassKg);
    }

    [Fact]
    public void GetThermalPowerMw_GraphiteModerator_IsLowerThanLightWater()
    {
        // Arrange
        ReactorCore lightWaterCore = CreateCore(ModeratorType.LightWater);
        lightWaterCore.AdjustControlRods(0.0);
        Reactor lightWaterReactor = CreateReactor(ReactorStateNames.NormalOperation, core: lightWaterCore);

        ReactorCore graphiteCore = CreateCore(ModeratorType.Graphite);
        graphiteCore.AdjustControlRods(0.0);
        Reactor graphiteReactor = CreateReactor(ReactorStateNames.NormalOperation, core: graphiteCore);

        // Act
        double lightWaterPower = lightWaterReactor.GetThermalPowerMw();
        double graphitePower = graphiteReactor.GetThermalPowerMw();

        // Assert
        Assert.True(graphitePower < lightWaterPower);
    }

    [Fact]
    public void Constructor_MissingScramState_ThrowsArgumentException()
    {
        // Arrange
        Dictionary<string, IReactorState> states = CreateStateMap();
        states.Remove(ReactorStateNames.ScramEmergency);

        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            new Reactor(CreateCore(), states, ReactorStateNames.ColdShutdown, new RecordingEventLog(), new FakeClock()));
    }

    [Fact]
    public void Cool_PositiveHeat_LowersEveryRodEqually()
    {
        // Arrange
        FuelRod rodA = CreateFuelRod();
        FuelRod rodB = CreateFuelRod();
        rodA.Heat(100.0, 10.0);
        rodB.Heat(100.0, 10.0);
        ReactorCore core = CreateCore(fuelRods: [rodA, rodB]);
        double tempBeforeA = rodA.TemperatureC;
        double tempBeforeB = rodB.TemperatureC;

        // Act
        core.Cool(50.0, 10.0);

        // Assert
        Assert.True(rodA.TemperatureC < tempBeforeA);
        Assert.Equal(rodA.TemperatureC, rodB.TemperatureC);
        Assert.Equal(tempBeforeB - rodB.TemperatureC, tempBeforeA - rodA.TemperatureC, precision: 9);
    }
}