namespace BorealIceworks.Core.Reactors;

/// <summary>
/// SCRAM emergency state (priority 4): enforces full control rod insertion each step,
/// locks rod adjustments, and only permits recovery to <see cref="ReactorStateNames.ColdShutdown"/> (D20).
/// </summary>
public sealed class ScramEmergencyState : ReactorStateBase
{
    private readonly double _scramRecoveryTemperatureC;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScramEmergencyState"/> class.
    /// </summary>
    /// <param name="scramRecoveryTemperatureC">The core temperature in °C below which recovery to cold shutdown is requested.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="scramRecoveryTemperatureC"/> is not finite.</exception>
    public ScramEmergencyState(double scramRecoveryTemperatureC)
    {
        _scramRecoveryTemperatureC = ValidateFiniteThreshold(scramRecoveryTemperatureC, nameof(scramRecoveryTemperatureC));
    }

    /// <inheritdoc />
    public override int SafetyPriority => 4;

    /// <inheritdoc />
    public override bool AcceptsTransitionTo(IReactorState target)
    {
        ArgumentNullException.ThrowIfNull(target);

        string targetName = target.GetStateName();
        return string.Equals(targetName, ReactorStateNames.ColdShutdown, StringComparison.Ordinal)
            || string.Equals(targetName, ReactorStateNames.ScramEmergency, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override bool CanAdjustControlRods() => false;

    /// <inheritdoc />
    public override string GetStateName() => ReactorStateNames.ScramEmergency;

    /// <inheritdoc />
    protected override void PrepareCore(ReactorCore core)
    {
        core.Scram();
    }

    /// <inheritdoc />
    protected override void RequestTransitions(Reactor reactor, ReactorContext context)
    {
        if (reactor.Core.CoreTemperatureC < _scramRecoveryTemperatureC
            && AreControlRodsFullyInserted(reactor.Core))
        {
            reactor.SetState(reactor.GetState(ReactorStateNames.ColdShutdown));
        }
    }
}