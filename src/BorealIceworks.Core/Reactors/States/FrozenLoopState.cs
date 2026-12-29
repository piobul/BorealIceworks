namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Frozen secondary loop state (priority 2): blocks secondary loop flow and requests recovery
/// to <see cref="ReactorStateNames.NormalOperation"/> once thawed (D20).
/// </summary>
public sealed class FrozenLoopState : ReactorStateBase
{
    private readonly double _frozenThawTemperatureC;

    /// <summary>
    /// Initializes a new instance of the <see cref="FrozenLoopState"/> class.
    /// </summary>
    /// <param name="frozenThawTemperatureC">The secondary loop temperature in °C above which thawing is complete.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="frozenThawTemperatureC"/> is not finite.</exception>
    public FrozenLoopState(double frozenThawTemperatureC)
    {
        _frozenThawTemperatureC = ValidateFiniteThreshold(frozenThawTemperatureC, nameof(frozenThawTemperatureC));
    }

    /// <inheritdoc />
    public override int SafetyPriority => 2;

    /// <inheritdoc />
    public override bool AcceptsTransitionTo(IReactorState target)
    {
        ArgumentNullException.ThrowIfNull(target);

        string targetName = target.GetStateName();
        return string.Equals(targetName, ReactorStateNames.NormalOperation, StringComparison.Ordinal)
            || string.Equals(targetName, ReactorStateNames.OverheatingAlert, StringComparison.Ordinal)
            || string.Equals(targetName, ReactorStateNames.ScramEmergency, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override bool CanFlowSecondaryLoop() => false;

    /// <inheritdoc />
    public override string GetStateName() => ReactorStateNames.FrozenLoop;

    /// <inheritdoc />
    protected override void RequestTransitions(Reactor reactor, ReactorContext context)
    {
        if (context.SecondaryLoopTemperatureC > _frozenThawTemperatureC)
        {
            reactor.SetState(reactor.GetState(ReactorStateNames.NormalOperation));
        }
    }
}