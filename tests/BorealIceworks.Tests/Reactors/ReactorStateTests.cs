using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Reactors;
using Xunit;

namespace BorealIceworks.Tests.Reactors;

public sealed class ReactorStateTests
{
    private static FuelRod CreateFuelRod(double massKg = 100.0, double enrichment = 0.2)
    {
        var fuel = new UraniumFuel(massKg, enrichment, "LEU", PhysicsConfig.Default.UraniumFuel);
        return new FuelRod(fuel, PhysicsConfig.Default.FuelRod);
    }

    private static ReactorCore CreateCore(double initialInsertion = 1.0, params FuelRod[] fuelRods)
    {
        FuelRod[] rods = fuelRods.Length > 0 ? fuelRods : [CreateFuelRod()];
        var controlRod = new ControlRod();
        controlRod.Insert(initialInsertion);
        return new ReactorCore(rods, [controlRod], PhysicsConfig.Default.ReactorCore);
    }

    private static PhysicsConfig CreateConfig(
        double? scramRecoveryTemperatureC = null,
        double? startupPowerThresholdMw = null,
        double? shutdownPowerThresholdMw = null,
        double? overheatClearTemperatureC = null,
        double? frozenThawTemperatureC = null,
        double? meltdownTemperatureC = null)
    {
        PhysicsConfig d = PhysicsConfig.Default;
        return new PhysicsConfig(
            d.FixedStepSeconds,
            d.MaxStepsPerUpdate,
            d.GameSecondsPerRealSecond,
            scramRecoveryTemperatureC ?? d.ScramRecoveryTemperatureC,
            startupPowerThresholdMw ?? d.StartupPowerThresholdMw,
            shutdownPowerThresholdMw ?? d.ShutdownPowerThresholdMw,
            overheatClearTemperatureC ?? d.OverheatClearTemperatureC,
            frozenThawTemperatureC ?? d.FrozenThawTemperatureC,
            meltdownTemperatureC ?? d.MeltdownTemperatureC,
            d.MeltdownDurationSeconds,
            d.UraniumFuel,
            d.MoxFuel,
            d.Moderator,
            d.FuelRod,
            d.ReactorCore);
    }

    private static Dictionary<string, IReactorState> CreateStates(PhysicsConfig? config = null)
    {
        PhysicsConfig cfg = config ?? PhysicsConfig.Default;
        return new Dictionary<string, IReactorState>
        {
            [ReactorStateNames.ColdShutdown] = new ColdShutdownState(cfg.StartupPowerThresholdMw),
            [ReactorStateNames.NormalOperation] = new NormalOperationState(cfg.ShutdownPowerThresholdMw),
            [ReactorStateNames.FrozenLoop] = new FrozenLoopState(cfg.FrozenThawTemperatureC),
            [ReactorStateNames.OverheatingAlert] = new OverheatingAlertState(cfg.OverheatClearTemperatureC),
            [ReactorStateNames.ScramEmergency] = new ScramEmergencyState(cfg.ScramRecoveryTemperatureC),
        };
    }

    private static Reactor CreateReactor(
        string initialStateName,
        ReactorCore? core = null,
        Dictionary<string, IReactorState>? states = null)
    {
        Dictionary<string, IReactorState> stateMap = states ?? CreateStates();
        return new Reactor(core ?? CreateCore(), stateMap, initialStateName);
    }

    public static IEnumerable<object[]> TransitionMatrixCases()
    {
        string[] allStates =
        [
            ReactorStateNames.ColdShutdown,
            ReactorStateNames.NormalOperation,
            ReactorStateNames.FrozenLoop,
            ReactorStateNames.OverheatingAlert,
            ReactorStateNames.ScramEmergency,
        ];

        HashSet<(string From, string To)> allowed =
        [
            (ReactorStateNames.ColdShutdown, ReactorStateNames.NormalOperation),
            (ReactorStateNames.ColdShutdown, ReactorStateNames.ScramEmergency),

            (ReactorStateNames.NormalOperation, ReactorStateNames.OverheatingAlert),
            (ReactorStateNames.NormalOperation, ReactorStateNames.FrozenLoop),
            (ReactorStateNames.NormalOperation, ReactorStateNames.ColdShutdown),
            (ReactorStateNames.NormalOperation, ReactorStateNames.ScramEmergency),

            (ReactorStateNames.FrozenLoop, ReactorStateNames.NormalOperation),
            (ReactorStateNames.FrozenLoop, ReactorStateNames.OverheatingAlert),
            (ReactorStateNames.FrozenLoop, ReactorStateNames.ScramEmergency),

            (ReactorStateNames.OverheatingAlert, ReactorStateNames.NormalOperation),
            (ReactorStateNames.OverheatingAlert, ReactorStateNames.ScramEmergency),

            (ReactorStateNames.ScramEmergency, ReactorStateNames.ColdShutdown),
            (ReactorStateNames.ScramEmergency, ReactorStateNames.ScramEmergency),
        ];

        foreach (string from in allStates)
        {
            foreach (string to in allStates)
            {
                yield return [from, to, allowed.Contains((from, to))];
            }
        }
    }

    [Theory]
    [MemberData(nameof(TransitionMatrixCases))]
    public void AcceptsTransitionTo_AllPairs_MatchesTable(string fromName, string toName, bool expected)
    {
        // Arrange
        Dictionary<string, IReactorState> states = CreateStates();
        IReactorState fromState = states[fromName];
        IReactorState toState = states[toName];

        // Act
        bool actual = fromState.AcceptsTransitionTo(toState);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(ReactorStateNames.ColdShutdown, 0)]
    [InlineData(ReactorStateNames.NormalOperation, 1)]
    [InlineData(ReactorStateNames.FrozenLoop, 2)]
    [InlineData(ReactorStateNames.OverheatingAlert, 3)]
    [InlineData(ReactorStateNames.ScramEmergency, 4)]
    public void SafetyPriority_MatchesTable(string stateName, int expectedPriority)
    {
        // Arrange
        Dictionary<string, IReactorState> states = CreateStates();
        IReactorState state = states[stateName];

        // Act
        int actual = state.SafetyPriority;

        // Assert
        Assert.Equal(expectedPriority, actual);
    }

    [Theory]
    [InlineData(ReactorStateNames.ColdShutdown, true, true)]
    [InlineData(ReactorStateNames.NormalOperation, true, true)]
    [InlineData(ReactorStateNames.FrozenLoop, true, false)]
    [InlineData(ReactorStateNames.OverheatingAlert, true, true)]
    [InlineData(ReactorStateNames.ScramEmergency, false, true)]
    public void Interlocks_MatchState(string stateName, bool expectedCanAdjustRods, bool expectedCanFlowSecondaryLoop)
    {
        // Arrange
        Dictionary<string, IReactorState> states = CreateStates();
        IReactorState state = states[stateName];

        // Act
        bool canAdjustRods = state.CanAdjustControlRods();
        bool canFlowSecondary = state.CanFlowSecondaryLoop();

        // Assert
        Assert.Equal(expectedCanAdjustRods, canAdjustRods);
        Assert.Equal(expectedCanFlowSecondaryLoop, canFlowSecondary);
    }

    [Fact]
    public void SetState_AfterScram_RejectsOtherRequests()
    {
        // Arrange
        Dictionary<string, IReactorState> states = CreateStates();
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency, states: states);

        // Act
        bool normalAccepted = reactor.SetState(states[ReactorStateNames.NormalOperation]);
        bool overheatAccepted = reactor.SetState(states[ReactorStateNames.OverheatingAlert]);
        bool frozenAccepted = reactor.SetState(states[ReactorStateNames.FrozenLoop]);

        // Assert
        Assert.False(normalAccepted);
        Assert.False(overheatAccepted);
        Assert.False(frozenAccepted);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void ScramUpdate_WithdrawnRods_ReinsertsThem()
    {
        // Arrange
        ReactorCore core = CreateCore(initialInsertion: 0.25);
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency, core: core);
        var context = new ReactorContext(
            fixedDtSeconds: 1.0,
            ambientTemperatureC: -10.0,
            heatRemovedMw: 0.0,
            secondaryLoopTemperatureC: 20.0);

        // Act
        reactor.UpdateTick(context);

        // Assert
        Assert.All(core.ControlRods, rod => Assert.Equal(1.0, rod.InsertionRatio));
    }

    [Fact]
    public void ScramRecovery_CoolCore_GoesToColdThenNormalWithoutFlapping()
    {
        // Arrange
        PhysicsConfig config = CreateConfig(
            scramRecoveryTemperatureC: 500.0,
            overheatClearTemperatureC: 900.0,
            meltdownTemperatureC: 1500.0,
            startupPowerThresholdMw: 10.0,
            shutdownPowerThresholdMw: 5.0);
        Dictionary<string, IReactorState> states = CreateStates(config);
        FuelRod rod = CreateFuelRod();
        ReactorCore core = CreateCore(initialInsertion: 1.0, fuelRods: rod);
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency, core: core, states: states);
        var context = new ReactorContext(
            fixedDtSeconds: 1.0,
            ambientTemperatureC: -10.0,
            heatRemovedMw: 0.0,
            secondaryLoopTemperatureC: 20.0);

        // Act 1: SCRAM step with cool core requests ColdShutdown
        reactor.UpdateTick(context);
        IReactorState? pendingAfterScram = reactor.PendingState;
        reactor.ApplyPendingState();

        // Assert 1: transitioned to ColdShutdown, rods still inserted so power is 0 (no flap back)
        Assert.Same(states[ReactorStateNames.ColdShutdown], pendingAfterScram);
        Assert.Same(states[ReactorStateNames.ColdShutdown], reactor.CurrentState);
        Assert.Null(reactor.PendingState);

        // Act 2: step in ColdShutdown with low power
        reactor.UpdateTick(context);
        reactor.ApplyPendingState();

        // Assert 2: stays in ColdShutdown
        Assert.Same(states[ReactorStateNames.ColdShutdown], reactor.CurrentState);
        Assert.Null(reactor.PendingState);

        // Act 3: withdraw rods above startup threshold and step
        core.AdjustControlRods(0.0);
        reactor.UpdateTick(context);
        reactor.ApplyPendingState();

        // Assert 3: transitioned to NormalOperation
        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.CurrentState);
    }

    [Fact]
    public void ScramUpdate_HotCore_StaysInScram()
    {
        // Arrange
        PhysicsConfig config = CreateConfig(scramRecoveryTemperatureC: 50.0);
        Dictionary<string, IReactorState> states = CreateStates(config);
        FuelRod hotRod = CreateFuelRod();
        hotRod.Heat(500.0, 20.0);
        ReactorCore core = CreateCore(initialInsertion: 0.5, fuelRods: hotRod);
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency, core: core, states: states);
        var context = new ReactorContext(
            fixedDtSeconds: 1.0,
            ambientTemperatureC: -10.0,
            heatRemovedMw: 0.0,
            secondaryLoopTemperatureC: 20.0);

        // Act
        reactor.UpdateTick(context);
        reactor.ApplyPendingState();

        // Assert
        Assert.Same(states[ReactorStateNames.ScramEmergency], reactor.CurrentState);
        Assert.Null(reactor.PendingState);
        Assert.All(core.ControlRods, rod => Assert.Equal(1.0, rod.InsertionRatio));
    }

    [Fact]
    public void NormalUpdate_LowPowerButRodsWithdrawn_StaysNormal()
    {
        // Arrange
        PhysicsConfig config = CreateConfig(
            shutdownPowerThresholdMw: 10_000.0,
            startupPowerThresholdMw: 20_000.0);
        Dictionary<string, IReactorState> states = CreateStates(config);
        ReactorCore core = CreateCore(initialInsertion: 0.0);
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, core: core, states: states);
        var context = new ReactorContext(
            fixedDtSeconds: 1.0,
            ambientTemperatureC: -10.0,
            heatRemovedMw: 0.0,
            secondaryLoopTemperatureC: 150.0);

        // Act
        reactor.UpdateTick(context);
        reactor.ApplyPendingState();

        // Assert
        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.CurrentState);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void FrozenUpdate_WarmLoop_RequestsNormal()
    {
        // Arrange
        PhysicsConfig config = CreateConfig(frozenThawTemperatureC: 50.0);
        Dictionary<string, IReactorState> states = CreateStates(config);
        Reactor reactor = CreateReactor(ReactorStateNames.FrozenLoop, states: states);
        var context = new ReactorContext(
            fixedDtSeconds: 1.0,
            ambientTemperatureC: -10.0,
            heatRemovedMw: 0.0,
            secondaryLoopTemperatureC: 75.0);

        // Act
        reactor.UpdateTick(context);

        // Assert
        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.PendingState);
    }

    [Fact]
    public void OverheatingUpdate_CooledCore_RequestsNormal()
    {
        // Arrange
        PhysicsConfig config = CreateConfig(
            overheatClearTemperatureC: 900.0,
            meltdownTemperatureC: 1500.0);
        Dictionary<string, IReactorState> states = CreateStates(config);
        ReactorCore core = CreateCore(initialInsertion: 1.0);
        Reactor reactor = CreateReactor(ReactorStateNames.OverheatingAlert, core: core, states: states);
        var context = new ReactorContext(
            fixedDtSeconds: 1.0,
            ambientTemperatureC: -10.0,
            heatRemovedMw: 0.0,
            secondaryLoopTemperatureC: 100.0);

        // Act
        reactor.UpdateTick(context);

        // Assert
        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.PendingState);
    }
}