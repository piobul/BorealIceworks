using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Events;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Reactors;
using BorealIceworks.Core.Simulation;
using Xunit;

namespace BorealIceworks.Tests.Reactors;

public sealed class ReactorStateTests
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
        var moderator = new Moderator(ModeratorType.LightWater, PhysicsConfig.Default.Moderator.GetEfficiencies());
        return new ReactorCore(rods, [controlRod], moderator, PhysicsConfig.Default.ReactorCore);
    }

    private static PhysicsConfig CreateConfig(
        double? scramRecoveryTemperatureC = null,
        double? startupPowerThresholdMw = null,
        double? shutdownPowerThresholdMw = null,
        double? overheatClearTemperatureC = null,
        double? frozenThawTemperatureC = null,
        double? meltdownTemperatureC = null,
        ControlRoomProperties? controlRoom = null)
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
            d.ReactorCore,
            controlRoom ?? d.ControlRoom,
            d.Cooling,
            d.PowerConversion,
            d.PowerGrid);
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
        return new Reactor(
            core ?? CreateCore(),
            stateMap,
            initialStateName,
            new RecordingEventLog(),
            new FakeClock());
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
        Dictionary<string, IReactorState> states = CreateStates();
        bool actual = states[fromName].AcceptsTransitionTo(states[toName]);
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
        Dictionary<string, IReactorState> states = CreateStates();
        Assert.Equal(expectedPriority, states[stateName].SafetyPriority);
    }

    [Theory]
    [InlineData(ReactorStateNames.ColdShutdown, true, true)]
    [InlineData(ReactorStateNames.NormalOperation, true, true)]
    [InlineData(ReactorStateNames.FrozenLoop, true, false)]
    [InlineData(ReactorStateNames.OverheatingAlert, true, true)]
    [InlineData(ReactorStateNames.ScramEmergency, false, true)]
    public void Interlocks_MatchState(string stateName, bool expectedCanAdjustRods, bool expectedCanFlowSecondaryLoop)
    {
        Dictionary<string, IReactorState> states = CreateStates();
        IReactorState state = states[stateName];
        Assert.Equal(expectedCanAdjustRods, state.CanAdjustControlRods());
        Assert.Equal(expectedCanFlowSecondaryLoop, state.CanFlowSecondaryLoop());
    }

    [Fact]
    public void SetState_AfterScram_RejectsOtherRequests()
    {
        Dictionary<string, IReactorState> states = CreateStates();
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency, states: states);

        Assert.False(reactor.SetState(states[ReactorStateNames.NormalOperation]));
        Assert.False(reactor.SetState(states[ReactorStateNames.OverheatingAlert]));
        Assert.False(reactor.SetState(states[ReactorStateNames.FrozenLoop]));
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void ScramUpdate_WithdrawnRods_ReinsertsThem()
    {
        ReactorCore core = CreateCore(initialInsertion: 0.25);
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency, core: core);
        var context = new ReactorContext(1.0, -10.0, 0.0, 20.0);

        reactor.UpdateTick(context);

        Assert.All(core.ControlRods, rod => Assert.Equal(1.0, rod.InsertionRatio));
    }

    [Fact]
    public void ScramRecovery_CoolCore_GoesToColdThenNormalWithoutFlapping()
    {
        PhysicsConfig config = CreateConfig(
            scramRecoveryTemperatureC: 500.0,
            overheatClearTemperatureC: 900.0,
            meltdownTemperatureC: 1500.0,
            startupPowerThresholdMw: 10.0,
            shutdownPowerThresholdMw: 5.0,
            controlRoom: new ControlRoomProperties(
                overheatEntryTemperatureC: 1000.0,
                frozenEntryTemperatureC: PhysicsConfig.Default.ControlRoom.FrozenEntryTemperatureC));
        Dictionary<string, IReactorState> states = CreateStates(config);
        FuelRod rod = CreateFuelRod();
        ReactorCore core = CreateCore(initialInsertion: 1.0, fuelRods: rod);
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency, core: core, states: states);
        var context = new ReactorContext(1.0, -10.0, 0.0, 20.0);

        reactor.UpdateTick(context);
        IReactorState? pendingAfterScram = reactor.PendingState;
        reactor.ApplyPendingState();

        Assert.Same(states[ReactorStateNames.ColdShutdown], pendingAfterScram);
        Assert.Same(states[ReactorStateNames.ColdShutdown], reactor.CurrentState);
        Assert.Null(reactor.PendingState);

        reactor.UpdateTick(context);
        reactor.ApplyPendingState();

        Assert.Same(states[ReactorStateNames.ColdShutdown], reactor.CurrentState);
        Assert.Null(reactor.PendingState);

        core.AdjustControlRods(0.0);
        reactor.UpdateTick(context);
        reactor.ApplyPendingState();

        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.CurrentState);
    }

    [Fact]
    public void ScramUpdate_HotCore_StaysInScram()
    {
        PhysicsConfig config = CreateConfig(scramRecoveryTemperatureC: 50.0);
        Dictionary<string, IReactorState> states = CreateStates(config);
        FuelRod hotRod = CreateFuelRod();
        hotRod.Heat(500.0, 20.0);
        ReactorCore core = CreateCore(initialInsertion: 0.5, fuelRods: hotRod);
        Reactor reactor = CreateReactor(ReactorStateNames.ScramEmergency, core: core, states: states);
        var context = new ReactorContext(1.0, -10.0, 0.0, 20.0);

        reactor.UpdateTick(context);
        reactor.ApplyPendingState();

        Assert.Same(states[ReactorStateNames.ScramEmergency], reactor.CurrentState);
        Assert.Null(reactor.PendingState);
        Assert.All(core.ControlRods, rod => Assert.Equal(1.0, rod.InsertionRatio));
    }

    [Fact]
    public void NormalUpdate_LowPowerButRodsWithdrawn_StaysNormal()
    {
        PhysicsConfig config = CreateConfig(
            shutdownPowerThresholdMw: 10_000.0,
            startupPowerThresholdMw: 20_000.0);
        Dictionary<string, IReactorState> states = CreateStates(config);
        ReactorCore core = CreateCore(initialInsertion: 0.0);
        Reactor reactor = CreateReactor(ReactorStateNames.NormalOperation, core: core, states: states);
        var context = new ReactorContext(1.0, -10.0, 0.0, 150.0);

        reactor.UpdateTick(context);
        reactor.ApplyPendingState();

        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.CurrentState);
        Assert.Null(reactor.PendingState);
    }

    [Fact]
    public void FrozenUpdate_WarmLoop_RequestsNormal()
    {
        PhysicsConfig config = CreateConfig(frozenThawTemperatureC: 50.0);
        Dictionary<string, IReactorState> states = CreateStates(config);
        Reactor reactor = CreateReactor(ReactorStateNames.FrozenLoop, states: states);
        var context = new ReactorContext(1.0, -10.0, 0.0, 75.0);

        reactor.UpdateTick(context);

        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.PendingState);
    }

    [Fact]
    public void OverheatingUpdate_CooledCore_RequestsNormal()
    {
        PhysicsConfig config = CreateConfig(
            overheatClearTemperatureC: 900.0,
            meltdownTemperatureC: 1500.0,
            controlRoom: new ControlRoomProperties(
                overheatEntryTemperatureC: 1000.0,
                frozenEntryTemperatureC: PhysicsConfig.Default.ControlRoom.FrozenEntryTemperatureC));
        Dictionary<string, IReactorState> states = CreateStates(config);
        ReactorCore core = CreateCore(initialInsertion: 1.0);
        Reactor reactor = CreateReactor(ReactorStateNames.OverheatingAlert, core: core, states: states);
        var context = new ReactorContext(1.0, -10.0, 0.0, 100.0);

        reactor.UpdateTick(context);

        Assert.Same(states[ReactorStateNames.NormalOperation], reactor.PendingState);
    }
}