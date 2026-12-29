namespace BorealIceworks.Core.Reactors;

/// <summary>
/// State pattern contract encapsulating reactor operating physics, transition rules, and control interlocks (D10, D20).
/// </summary>
public interface IReactorState
{
    /// <summary>
    /// Gets the safety priority used to arbitrate competing deferred transition requests.
    /// </summary>
    int SafetyPriority { get; }

    /// <summary>
    /// Determines whether a transition from this state to <paramref name="target"/> is permitted.
    /// </summary>
    /// <param name="target">The requested target state.</param>
    /// <returns><see langword="true"/> if the transition is accepted; otherwise <see langword="false"/>.</returns>
    bool AcceptsTransitionTo(IReactorState target);

    /// <summary>
    /// Advances reactor physics for a single fixed step under this state.
    /// </summary>
    /// <param name="reactor">The owning reactor context.</param>
    /// <param name="context">The immutable step context.</param>
    void UpdatePhysics(Reactor reactor, ReactorContext context);

    /// <summary>
    /// Indicates whether control rod adjustments are permitted in this state.
    /// </summary>
    /// <returns><see langword="true"/> if control rods can be adjusted; otherwise <see langword="false"/>.</returns>
    bool CanAdjustControlRods();

    /// <summary>
    /// Indicates whether secondary loop steam flow is permitted in this state.
    /// </summary>
    /// <returns><see langword="true"/> if secondary loop flow is permitted; otherwise <see langword="false"/>.</returns>
    bool CanFlowSecondaryLoop();

    /// <summary>
    /// Gets the canonical state identifier used for lookup and persistence.
    /// </summary>
    /// <returns>The state name.</returns>
    string GetStateName();
}