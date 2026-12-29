using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Reactors;
using Xunit;

namespace BorealIceworks.Tests.Reactors;

public sealed class ReactorTests
{
    private sealed class StubReactorState : IReactorState
    {
        private readonly string _name;
        private readonly Func<IReactorState, bool> _acceptsTransition;

        public StubReactorState(
            string name,
            int safetyPriority,
            Func<IReactorState, bool>? acceptsTransition = null)
        {
            _name = name;
            SafetyPriority = safetyPriority;
            _acceptsTransition = acceptsTransition ?? (_ => true);
        }

        public int SafetyPriority { get; }

        public bool AcceptsTransitionTo(IReactorState target) => _acceptsTransition(target);

        public void UpdatePhysics(Reactor reactor, ReactorContext context)
        {
        }

        public bool CanAdjustControlRods() => true;

        public bool CanFlowSecondaryLoop() => true;

        public string GetStateName() => _name;
    }

    private static FuelRod CreateFuelRod(double massKg = 100.0, double enrichment = 0.2)
    {
        var fuel = new UraniumFuel(massKg, enrichment, "LEU", PhysicsConfig.Default.UraniumFuel);
        return new FuelRod(fuel, PhysicsConfig.Default.FuelRod);
    }

    private static ReactorCore CreateCore(params FuelRod[] fuelRods)
    {
        FuelRod[] rods = fuelRods.Length > 0 ? fuelRods : [CreateFuelRod()];
        return new ReactorCore(rods, [new ControlRod()], PhysicsConfig.Default.ReactorCore);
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
            [ReactorStateNames.ScramEmergency] = scram ?? new StubReactorState(ReactorStateNames.ScramEmergency, 4),
        };
    }

    [Fact]
    public void SetState_RejectedTarget_ReturnsFalseAndKeepsPendingEmpty()
    {
        // Arrange
        var states = CreateStateMap(
            cold: new StubReactorState(ReactorStateNames.ColdShutdown, 0, _ => false));
        var reactor = new Reactor(CreateCore(), states, ReactorStateNames.ColdShutdown);
        IReactorState target = states[ReactorStateNames.NormalOperation];

        // Act
        bool accepted = reactor.SetState(target);

        // Assert
        Assert.False(accepted);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void SetState_CurrentState_ReturnsTrueAndStoresNothing()
    {
        // Arrange
        var states = CreateStateMap();
        var reactor = new Reactor(CreateCore(), states, ReactorStateNames.NormalOperation);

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
        var states = CreateStateMap();
        var reactor = new Reactor(CreateCore(), states, ReactorStateNames.NormalOperation);
        IReactorState frozen = states[ReactorStateNames.FrozenLoop];
        IReactorState overheat = states[ReactorStateNames.OverheatingAlert];
        reactor.SetState(frozen);

        // Act
        bool accepted = reactor.SetState(overheat);

        // Assert
        Assert.True(accepted);
        Assert.Same(overheat, reactor.PendingState);
    }

    [Fact]
    public void SetState_EqualPriority_KeepsEarlierRequest()
    {
        // Arrange
        var states = CreateStateMap();
        var reactor = new Reactor(CreateCore(), states, ReactorStateNames.NormalOperation);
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
            normal: new StubReactorState(
                ReactorStateNames.NormalOperation,
                1,
                _ => allowTransition));
        var reactor = new Reactor(CreateCore(), states, ReactorStateNames.NormalOperation);
        IReactorState target = states[ReactorStateNames.OverheatingAlert];
        reactor.SetState(target);
        allowTransition = false;

        // Act
        reactor.ApplyPendingState();

        // Assert
        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.CurrentState);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void TriggerScram_WithPendingRequest_SwitchesAndClearsPending()
    {
        // Arrange
        var states = CreateStateMap();
        var reactor = new Reactor(CreateCore(), states, ReactorStateNames.NormalOperation);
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
        var states = CreateStateMap();
        var reactor = new Reactor(CreateCore(), states, ReactorStateNames.ScramEmergency);
        IReactorState initialState = reactor.CurrentState;

        // Act
        reactor.TriggerScram();

        // Assert
        Assert.Same(initialState, reactor.CurrentState);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void Constructor_MissingScramState_ThrowsArgumentException()
    {
        // Arrange
        var states = CreateStateMap();
        states.Remove(ReactorStateNames.ScramEmergency);

        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            new Reactor(CreateCore(), states, ReactorStateNames.ColdShutdown));
    }

    [Fact]
    public void Cool_PositiveHeat_LowersEveryRodEqually()
    {
        // Arrange
        FuelRod rodA = CreateFuelRod();
        FuelRod rodB = CreateFuelRod();
        rodA.Heat(100.0, 10.0);
        rodB.Heat(100.0, 10.0);
        ReactorCore core = CreateCore(rodA, rodB);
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