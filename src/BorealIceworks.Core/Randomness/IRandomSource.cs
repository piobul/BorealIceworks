namespace BorealIceworks.Core.Randomness;

/// <summary>
/// Provides deterministic pseudo-random numbers in the half-open unit interval [0.0, 1.0).
/// </summary>
public interface IRandomSource
{
    /// <summary>
    /// Returns a pseudo-random floating-point number greater than or equal to 0.0 and less than 1.0.
    /// </summary>
    /// <returns>A double-precision floating-point number in the range [0.0, 1.0).</returns>
    double NextDouble();
}