namespace BorealIceworks.Core.Reactors;

/// <summary>
/// State pattern context managing deferred state transitions, immediate SCRAM, and physics delegation (D6, D10, D20).
/// </summary>
public sealed class Reactor
{
    private readonly Dictionary<string, IReactorState> _states;
    private readonly IReactorState _scramState;

    /// <summary>
    /// Initializes a new instance of the <see cref="Reactor"/> class.
    /// </summary>
    /// <param name="core">The underlying reactor core aggregate.</param>
    /// <param name="states">The registry of available reactor states keyed by canonical name.</param>
    /// <param name="initialStateName">The name of the initial state in <paramref name="states"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="core"/>, <paramref name="states"/>, or <paramref name="initialStateName"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="initialStateName"/> or <see cref="ReactorStateNames.ScramEmergency"/> is not present in <paramref name="states"/>.
    /// </exception>
    public Reactor(
        ReactorCore core,
        IReadOnlyDictionary<string, IReactorState> states,
        string initialStateName)
    {
        ArgumentNullException.ThrowIfNull(core);
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(initialStateName);

        _states = new Dictionary<string, IReactorState>(states);

        if (!_states.TryGetValue(ReactorStateNames.ScramEmergency, out IReactorState? scramState) || scramState is null)
        {
            throw new ArgumentException(
                $"State dictionary must contain '{ReactorStateNames.ScramEmergency}'.",
                nameof(states));
        }

        if (!_states.TryGetValue(initialStateName, out IReactorState? initialState) || initialState is null)
        {
            throw new ArgumentException(
                $"Initial state '{initialStateName}' was not found in the state dictionary.",
                nameof(initialStateName));
        }

        Core = core;
        _scramState = scramState;
        CurrentState = initialState;
    }

    /// <summary>
    /// Gets the reactor core owned by this context.
    /// </summary>
    public ReactorCore Core { get; }

    /// <summary>
    /// Gets the currently active reactor state.
    /// </summary>
    public IReactorState CurrentState { get; private set; }

    /// <summary>
    /// Gets the pending deferred state transition request, or <see langword="null"/> if none is queued.
    /// </summary>
    public IReactorState? PendingState { get; private set; }

    /// <summary>
    /// Retrieves a registered reactor state by its canonical name.
    /// </summary>
    /// <param name="stateName">The canonical state name from <see cref="ReactorStateNames"/>.</param>
    /// <returns>The registered <see cref="IReactorState"/> instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stateName"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="stateName"/> is not registered.</exception>
    public IReactorState GetState(string stateName)
    {
        ArgumentNullException.ThrowIfNull(stateName);

        if (!_states.TryGetValue(stateName, out IReactorState? state) || state is null)
        {
            throw new ArgumentException(
                $"State '{stateName}' is not registered in Reactor.",
                nameof(stateName));
        }

        return state;
    }

    /// <summary>
    /// Requests a deferred transition to <paramref name="target"/>, arbitrated by <see cref="IReactorState.SafetyPriority"/>.
    /// </summary>
    /// <param name="target">The requested target state.</param>
    /// <returns><see langword="true"/> if accepted (or already current); <see langword="false"/> if rejected by <see cref="CurrentState"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="target"/> is <see langword="null"/>.</exception>
    public bool SetState(IReactorState target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (ReferenceEquals(target, CurrentState))
        {
            return true;
        }

        if (!CurrentState.AcceptsTransitionTo(target))
        {
            return false;
        }

        if (PendingState is null || target.SafetyPriority > PendingState.SafetyPriority)
        {
            PendingState = target;
        }

        return true;
    }

    /// <summary>
    /// Re-validates and applies <see cref="PendingState"/> if still accepted, then always clears <see cref="PendingState"/>.
    /// </summary>
    public void ApplyPendingState()
    {
        IReactorState? candidate = PendingState;
        PendingState = null;

        if (candidate is null || ReferenceEquals(candidate, CurrentState))
        {
            return;
        }

        if (CurrentState.AcceptsTransitionTo(candidate))
        {
            CurrentState = candidate;
        }
    }

    /// <summary>
    /// Immediately switches to the SCRAM state and clears any pending transition unless already in SCRAM.
    /// </summary>
    public void TriggerScram()
    {
        if (ReferenceEquals(CurrentState, _scramState))
        {
            return;
        }

        CurrentState = _scramState;
        PendingState = null;
    }

    /// <summary>
    /// Delegates a fixed-step physics update to <see cref="CurrentState"/>.
    /// </summary>
    /// <param name="context">The immutable step context.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is <see langword="null"/>.</exception>
    public void UpdateTick(ReactorContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        CurrentState.UpdatePhysics(this, context);
    }
}