namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Overheating alert state (priority 3): requests return to <see cref="ReactorStateNames.NormalOperation"/>
/// once core temperature drops below the clear threshold (D20).
/// </summary>
public sealed class OverheatingAlertState : ReactorStateBase
{
    private readonly double _overheatClearTemperatureC;

    /// <summary>
    /// Initializes a new instance of the <see cref="OverheatingAlertState"/> class.
    /// </summary>
    /// <param name="overheatClearTemperatureC">The core temperature in °C below which overheating clears.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="overheatClearTemperatureC"/> is not finite.</exception>
    public OverheatingAlertState(double overheatClearTemperatureC)
    {
        _overheatClearTemperatureC = ValidateFiniteThreshold(overheatClearTemperatureC, nameof(overheatClearTemperatureC));
    }

    /// <inheritdoc />
    public override int SafetyPriority => 3;

    /// <inheritdoc />
    public override bool AcceptsTransitionTo(IReactorState target)
    {
        ArgumentNullException.ThrowIfNull(target);

        string targetName = target.GetStateName();
        return string.Equals(targetName, ReactorStateNames.NormalOperation, StringComparison.Ordinal)
            || string.Equals(targetName, ReactorStateNames.ScramEmergency, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override string GetStateName() => ReactorStateNames.OverheatingAlert;

    /// <inheritdoc />
    protected override void RequestTransitions(Reactor reactor, ReactorContext context)
    {
        if (reactor.Core.CoreTemperatureC < _overheatClearTemperatureC)
        {
            reactor.SetState(reactor.GetState(ReactorStateNames.NormalOperation));
        }
    }
}