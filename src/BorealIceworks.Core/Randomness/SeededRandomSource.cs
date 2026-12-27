namespace BorealIceworks.Core.Randomness;

/// <summary>
/// Deterministic <see cref="IRandomSource"/> backed by a seeded <see cref="Random"/> instance (D3, D16).
/// </summary>
/// <remarks>
/// This is the sole type in <c>BorealIceworks.Core</c> permitted to instantiate <see cref="Random"/>.
/// </remarks>
public sealed class SeededRandomSource : IRandomSource
{
    private readonly Random _random;

    /// <summary>
    /// Initializes a new instance of <see cref="SeededRandomSource"/> starting at draw count 0.
    /// </summary>
    /// <param name="seed">The seed used to initialize the underlying pseudo-random number generator.</param>
    public SeededRandomSource(int seed)
        : this(seed, 0)
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="SeededRandomSource"/> positioned after <paramref name="drawCount"/> draws.
    /// </summary>
    /// <param name="seed">The seed used to initialize the underlying pseudo-random number generator.</param>
    /// <param name="drawCount">The number of initial draws to discard to restore generator state.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="drawCount"/> is negative.</exception>
    public SeededRandomSource(int seed, long drawCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(drawCount);

        _random = new Random(seed);
        for (long i = 0; i < drawCount; i++)
        {
            _ = _random.NextDouble();
        }

        DrawCount = drawCount;
    }

    /// <summary>
    /// Gets the total number of draws performed from this instance, including any discarded during construction.
    /// </summary>
    public long DrawCount { get; private set; }

    /// <inheritdoc />
    public double NextDouble()
    {
        double value = _random.NextDouble();
        DrawCount++;
        return value;
    }
}