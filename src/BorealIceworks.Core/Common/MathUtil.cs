namespace BorealIceworks.Core.Common;

/// <summary>
/// Provides shared numerical helper methods for simulation calculations.
/// </summary>
public static class MathUtil
{
    /// <summary>
    /// Restricts a finite value to the inclusive range defined by <paramref name="min"/> and <paramref name="max"/>.
    /// </summary>
    /// <param name="value">The value to clamp.</param>
    /// <param name="min">The inclusive lower bound.</param>
    /// <param name="max">The inclusive upper bound.</param>
    /// <returns>
    /// <paramref name="min"/> if <paramref name="value"/> is less than <paramref name="min"/>;
    /// <paramref name="max"/> if <paramref name="value"/> is greater than <paramref name="max"/>;
    /// otherwise <paramref name="value"/>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="value"/>, <paramref name="min"/>, or <paramref name="max"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="min"/> is greater than <paramref name="max"/>.
    /// </exception>
    public static double Clamp(double value, double min, double max)
    {
        if (!IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Value must be a finite number.");
        }

        if (!IsFinite(min))
        {
            throw new ArgumentOutOfRangeException(nameof(min), min, "Minimum bound must be a finite number.");
        }

        if (!IsFinite(max))
        {
            throw new ArgumentOutOfRangeException(nameof(max), max, "Maximum bound must be a finite number.");
        }

        if (min > max)
        {
            throw new ArgumentException("Minimum bound must not be greater than maximum bound", nameof(min));
        }

        if (value < min)
        {
            return min;
        }

        if (value > max)
        {
            return max;
        }

        return value;
    }

    /// <summary>
    /// Determines whether the specified value is finite (neither <see cref="double.NaN"/> nor infinite).
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is finite; otherwise <see langword="false"/>.</returns>
    public static bool IsFinite(double value) => double.IsFinite(value);
}