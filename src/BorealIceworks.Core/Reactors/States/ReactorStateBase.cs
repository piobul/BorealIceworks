namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Template method base class for concrete reactor operating states (D10, D20).
/// </summary>
public abstract class ReactorStateBase : IReactorState
{
    private const double ControlRodFullyInsertedThreshold = 1.0;

    /// <inheritdoc />
    public abstract int SafetyPriority { get; }

    /// <inheritdoc />
    public abstract bool AcceptsTransitionTo(IReactorState target);

    /// <summary>
    /// Executes one fixed-step physics update using the template method sequence:
    /// <see cref="PrepareCore"/>, <see cref="ReactorCore.Tick"/>, <see cref="ReactorCore.Cool"/>, and <see cref="RequestTransitions"/>.
    /// </summary>
    /// <param name="reactor">The owning reactor context.</param>
    /// <param name="context">The immutable step context.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="reactor"/> or <paramref name="context"/> is <see langword="null"/>.
    /// </exception>
    public void UpdatePhysics(Reactor reactor, ReactorContext context)
    {
        ArgumentNullException.ThrowIfNull(reactor);
        ArgumentNullException.ThrowIfNull(context);

        PrepareCore(reactor.Core);
        reactor.Core.Tick(context.FixedDtSeconds);
        reactor.Core.Cool(context.HeatRemovedMw, context.FixedDtSeconds);
        RequestTransitions(reactor, context);
    }

    /// <inheritdoc />
    public virtual bool CanAdjustControlRods() => true;

    /// <inheritdoc />
    public virtual bool CanFlowSecondaryLoop() => true;

    /// <inheritdoc />
    public abstract string GetStateName();

    /// <summary>
    /// Prepares the reactor core before ticking and cooling.
    /// </summary>
    /// <param name="core">The reactor core aggregate.</param>
    protected virtual void PrepareCore(ReactorCore core)
    {
    }

    /// <summary>
    /// Evaluates post-step conditions and requests deferred transitions on <paramref name="reactor"/>.
    /// </summary>
    /// <param name="reactor">The owning reactor context.</param>
    /// <param name="context">The immutable step context.</param>
    protected abstract void RequestTransitions(Reactor reactor, ReactorContext context);

    /// <summary>
    /// Validates that a finite threshold value is supplied.
    /// </summary>
    /// <param name="value">The threshold value.</param>
    /// <param name="paramName">The caller parameter name.</param>
    /// <returns>The validated finite threshold value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value"/> is not finite.</exception>
    protected static double ValidateFiniteThreshold(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"{paramName} must be a finite number.");
        }

        return value;
    }

    /// <summary>
    /// Determines whether all control rods in <paramref name="core"/> are fully inserted.
    /// </summary>
    /// <param name="core">The reactor core aggregate.</param>
    /// <returns><see langword="true"/> if every control rod is fully inserted; otherwise <see langword="false"/>.</returns>
    protected static bool AreControlRodsFullyInserted(ReactorCore core)
    {
        IReadOnlyList<ControlRod> rods = core.ControlRods;
        for (int i = 0; i < rods.Count; i++)
        {
            if (rods[i].InsertionRatio < ControlRodFullyInsertedThreshold)
            {
                return false;
            }
        }

        return true;
    }
}