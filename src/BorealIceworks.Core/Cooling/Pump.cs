using BorealIceworks.Core.Common;

namespace BorealIceworks.Core.Cooling;

/// <summary>
/// Represents a coolant pump with clamped flow rate ratio and damage state (D26).
/// </summary>
public sealed class Pump
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Pump"/> class.
    /// </summary>
    /// <param name="initialFlowRateRatio">The initial flow rate ratio, clamped to [0, 1].</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="initialFlowRateRatio"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public Pump(double initialFlowRateRatio = 1.0)
    {
        SetFlowRate(initialFlowRateRatio);
    }

    /// <summary>
    /// Gets the configured pump flow rate ratio in [0, 1].
    /// </summary>
    public double FlowRateRatio { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the pump is damaged.
    /// </summary>
    public bool IsDamaged { get; private set; }

    /// <summary>
    /// Gets the effective flow rate ratio, returning <c>0.0</c> when damaged.
    /// </summary>
    public double EffectiveFlowRatio => IsDamaged ? 0.0 : FlowRateRatio;

    /// <summary>
    /// Sets the pump flow rate ratio, clamped to [0, 1].
    /// </summary>
    /// <param name="rateRatio">The target flow rate ratio.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="rateRatio"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public void SetFlowRate(double rateRatio)
    {
        if (!double.IsFinite(rateRatio))
        {
            throw new ArgumentOutOfRangeException(
                nameof(rateRatio),
                rateRatio,
                "rateRatio must be a finite number.");
        }

        FlowRateRatio = MathUtil.Clamp(rateRatio, 0.0, 1.0);
    }

    /// <summary>
    /// Marks the pump as damaged, reducing its effective flow ratio to zero.
    /// </summary>
    public void Damage()
    {
        IsDamaged = true;
    }

    /// <summary>
    /// Repairs the pump so its effective flow ratio matches <see cref="FlowRateRatio"/>.
    /// </summary>
    public void Repair()
    {
        IsDamaged = false;
    }
}