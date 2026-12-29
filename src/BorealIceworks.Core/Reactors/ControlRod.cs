using BorealIceworks.Core.Common;

namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Represents a neutron-absorbing control rod whose normalized insertion position ranges from 0 (withdrawn) to 1 (fully inserted) (D22).
/// </summary>
public sealed class ControlRod
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ControlRod"/> class in the fully inserted position (<c>1.0</c>).
    /// </summary>
    public ControlRod()
    {
        InsertionRatio = 1.0;
    }

    /// <summary>
    /// Gets the normalized control rod insertion ratio in the inclusive interval [0, 1],
    /// where <c>1.0</c> is fully inserted and <c>0.0</c> is fully withdrawn.
    /// </summary>
    public double InsertionRatio { get; private set; }

    /// <summary>
    /// Sets the absolute control rod insertion position, clamped to the inclusive interval [0, 1].
    /// </summary>
    /// <param name="levelRatio">The target insertion ratio.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="levelRatio"/> is <see cref="double.NaN"/> or infinite.
    /// The current <see cref="InsertionRatio"/> remains unchanged.
    /// </exception>
    public void Insert(double levelRatio)
    {
        InsertionRatio = MathUtil.Clamp(levelRatio, 0.0, 1.0);
    }
}