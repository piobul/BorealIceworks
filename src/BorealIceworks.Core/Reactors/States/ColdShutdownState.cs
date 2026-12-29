namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Cold shutdown state (priority 0): allows startup to <see cref="ReactorStateNames.NormalOperation"/>
/// or emergency transition to <see cref="ReactorStateNames.ScramEmergency"/> (D20).
/// </summary>
public sealed class ColdShutdownState : ReactorStateBase
{
    private readonly double _startupPowerThresholdMw;

    /// <summary>
    /// Initializes a new instance of the <see cref="ColdShutdownState"/> class.
    /// </summary>
    /// <param name="startupPowerThresholdMw">The thermal power threshold in MWt required to request startup.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="startupPowerThresholdMw"/> is not finite.</exception>
    public ColdShutdownState(double startupPowerThresholdMw)
    {
        _startupPowerThresholdMw = ValidateFiniteThreshold(startupPowerThresholdMw, nameof(startupPowerThresholdMw));
    }

    /// <inheritdoc />
    public override int SafetyPriority => 0;

    /// <inheritdoc />
    public override bool AcceptsTransitionTo(IReactorState target)
    {
        ArgumentNullException.ThrowIfNull(target);

        string targetName = target.GetStateName();
        return string.Equals(targetName, ReactorStateNames.NormalOperation, StringComparison.Ordinal)
            || string.Equals(targetName, ReactorStateNames.ScramEmergency, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override string GetStateName() => ReactorStateNames.ColdShutdown;

    /// <inheritdoc />
    protected override void RequestTransitions(Reactor reactor, ReactorContext context)
    {
        if (reactor.Core.GetTotalThermalPowerMw() >= _startupPowerThresholdMw)
        {
            reactor.SetState(reactor.GetState(ReactorStateNames.NormalOperation));
        }
    }
}