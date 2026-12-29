namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Normal operation state (priority 1): allows transitions to overheating, frozen loop,
/// cold shutdown, or SCRAM (D20).
/// </summary>
public sealed class NormalOperationState : ReactorStateBase
{
    private readonly double _shutdownPowerThresholdMw;

    /// <summary>
    /// Initializes a new instance of the <see cref="NormalOperationState"/> class.
    /// </summary>
    /// <param name="shutdownPowerThresholdMw">The thermal power threshold in MWt below which shutdown is requested.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="shutdownPowerThresholdMw"/> is not finite.</exception>
    public NormalOperationState(double shutdownPowerThresholdMw)
    {
        _shutdownPowerThresholdMw = ValidateFiniteThreshold(shutdownPowerThresholdMw, nameof(shutdownPowerThresholdMw));
    }

    /// <inheritdoc />
    public override int SafetyPriority => 1;

    /// <inheritdoc />
    public override bool AcceptsTransitionTo(IReactorState target)
    {
        ArgumentNullException.ThrowIfNull(target);

        string targetName = target.GetStateName();
        return string.Equals(targetName, ReactorStateNames.OverheatingAlert, StringComparison.Ordinal)
            || string.Equals(targetName, ReactorStateNames.FrozenLoop, StringComparison.Ordinal)
            || string.Equals(targetName, ReactorStateNames.ColdShutdown, StringComparison.Ordinal)
            || string.Equals(targetName, ReactorStateNames.ScramEmergency, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override string GetStateName() => ReactorStateNames.NormalOperation;

    /// <inheritdoc />
    protected override void RequestTransitions(Reactor reactor, ReactorContext context)
    {
        if (reactor.Core.GetTotalThermalPowerMw() < _shutdownPowerThresholdMw
            && AreControlRodsFullyInserted(reactor.Core))
        {
            reactor.SetState(reactor.GetState(ReactorStateNames.ColdShutdown));
        }
    }
}