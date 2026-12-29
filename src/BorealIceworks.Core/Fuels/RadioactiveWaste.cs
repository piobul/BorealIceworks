namespace BorealIceworks.Core.Fuels;

/// <summary>
/// Represents a batch of spent radioactive waste decaying exponentially over simulation time (D2, D21).
/// </summary>
public sealed class RadioactiveWaste
{
    private readonly double _halfLifeSeconds;

    /// <summary>
    /// Initializes a new instance of the <see cref="RadioactiveWaste"/> class.
    /// </summary>
    /// <param name="massKg">The waste mass in kilograms (non-negative).</param>
    /// <param name="activityBq">The initial radioactivity in becquerels (non-negative).</param>
    /// <param name="halfLifeSeconds">The radioactive half-life in simulation seconds (strictly positive).</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any value is <see cref="double.NaN"/> or infinite,
    /// when <paramref name="massKg"/> or <paramref name="activityBq"/> is negative,
    /// or when <paramref name="halfLifeSeconds"/> is less than or equal to zero.
    /// </exception>
    public RadioactiveWaste(double massKg, double activityBq, double halfLifeSeconds)
    {
        if (!double.IsFinite(massKg) || massKg < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(massKg),
                massKg,
                "Waste mass must be a finite, non-negative number.");
        }

        if (!double.IsFinite(activityBq) || activityBq < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(activityBq),
                activityBq,
                "Waste activity must be a finite, non-negative number.");
        }

        if (!double.IsFinite(halfLifeSeconds) || halfLifeSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(halfLifeSeconds),
                halfLifeSeconds,
                "Half-life must be a finite, positive number.");
        }

        MassKg = massKg;
        InitialActivityBq = activityBq;
        _halfLifeSeconds = halfLifeSeconds;
    }

    /// <summary>
    /// Gets the waste mass in kilograms.
    /// </summary>
    public double MassKg { get; }

    /// <summary>
    /// Gets the initial radioactivity in becquerels.
    /// </summary>
    public double InitialActivityBq { get; }

    /// <summary>
    /// Gets the radioactive half-life in simulation seconds for internal waste accumulation.
    /// </summary>
    internal double HalfLifeSeconds => _halfLifeSeconds;

    /// <summary>
    /// Combines this waste batch with <paramref name="other"/> into a new instance by summing masses and initial activities.
    /// </summary>
    /// <remarks>
    /// Simplification: batch age is not tracked, so activities are summed directly without accounting for prior decay.
    /// </remarks>
    /// <param name="other">The waste batch to combine with this instance.</param>
    /// <returns>
    /// A new <see cref="RadioactiveWaste"/> instance with summed mass and initial activity and the shared half-life.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="other"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="other"/> has a different half-life than this instance.
    /// </exception>
    public RadioactiveWaste Combine(RadioactiveWaste other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (_halfLifeSeconds != other._halfLifeSeconds)
        {
            throw new ArgumentException(
                "Cannot combine radioactive waste batches with different half-lives.",
                nameof(other));
        }

        return new RadioactiveWaste(
            MassKg + other.MassKg,
            InitialActivityBq + other.InitialActivityBq,
            _halfLifeSeconds);
    }

    /// <summary>
    /// Calculates the remaining radioactivity in becquerels after <paramref name="elapsedSeconds"/> simulation seconds.
    /// </summary>
    /// <param name="elapsedSeconds">The elapsed decay duration in simulation seconds (non-negative).</param>
    /// <returns>The remaining activity computed as <c>activity * 2^(-elapsed / halfLife)</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="elapsedSeconds"/> is negative, <see cref="double.NaN"/>, or infinite.
    /// </exception>
    public double GetRemainingActivity(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(elapsedSeconds),
                elapsedSeconds,
                "Elapsed time must be a finite, non-negative number.");
        }

        return InitialActivityBq * Math.Pow(2.0, -elapsedSeconds / _halfLifeSeconds);
    }
}