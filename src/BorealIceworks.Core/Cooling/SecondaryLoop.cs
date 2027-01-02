using BorealIceworks.Core.Common;

namespace BorealIceworks.Core.Cooling;

/// <summary>
/// Represents the secondary steam loop with freeze/thaw hysteresis and steam generation (D20, D26).
/// </summary>
public sealed class SecondaryLoop
{
    private readonly CoolingProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="SecondaryLoop"/> class.
    /// </summary>
    /// <param name="properties">The validated cooling properties.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="properties"/> is <see langword="null"/>.
    /// </exception>
    public SecondaryLoop(CoolingProperties properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        _properties = properties;
        TemperatureC = _properties.SecondaryInitialTemperatureC;
        IsFrozen = TemperatureC < _properties.SecondaryFreezeTemperatureC;
    }

    /// <summary>
    /// Gets the current secondary loop temperature in degrees Celsius.
    /// </summary>
    public double TemperatureC { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the secondary loop is currently frozen.
    /// </summary>
    public bool IsFrozen { get; private set; }

    /// <summary>
    /// Adds thermal power to the secondary loop using explicit Euler integration.
    /// </summary>
    /// <param name="mw">The non-negative thermal power added in MW.</param>
    /// <param name="dt">The time step duration in seconds.</param>
    public void AddHeat(double mw, double dt)
    {
        ValidateNonNegativePower(mw, nameof(mw));
        ValidateFinite(dt, nameof(dt));

        if (dt <= 0.0 || mw == 0.0)
        {
            return;
        }

        double deltaTempC = (mw * dt) / _properties.SecondaryHeatCapacityMjPerC;
        UpdateTemperature(TemperatureC + deltaTempC);
    }

    /// <summary>
    /// Removes thermal power from the secondary loop using explicit Euler integration.
    /// </summary>
    /// <param name="mw">The non-negative thermal power removed in MW.</param>
    /// <param name="dt">The time step duration in seconds.</param>
    public void RemoveHeat(double mw, double dt)
    {
        ValidateNonNegativePower(mw, nameof(mw));
        ValidateFinite(dt, nameof(dt));

        if (dt <= 0.0 || mw == 0.0)
        {
            return;
        }

        double deltaTempC = (mw * dt) / _properties.SecondaryHeatCapacityMjPerC;
        UpdateTemperature(TemperatureC - deltaTempC);
    }

    /// <summary>
    /// Applies ambient heat exchange using explicit Euler integration.
    /// </summary>
    /// <param name="ambientC">The ambient temperature in degrees Celsius.</param>
    /// <param name="lossMultiplier">The non-negative ambient loss multiplier.</param>
    /// <param name="dt">The time step duration in seconds.</param>
    public void ApplyAmbientLoss(double ambientC, double lossMultiplier, double dt)
    {
        ValidateFinite(ambientC, nameof(ambientC));
        ValidateFinite(lossMultiplier, nameof(lossMultiplier));
        ArgumentOutOfRangeException.ThrowIfNegative(lossMultiplier);
        ValidateFinite(dt, nameof(dt));

        if (dt <= 0.0 || lossMultiplier == 0.0)
        {
            return;
        }

        double lossMw = _properties.SecondaryAmbientLossMwPerC * lossMultiplier * (TemperatureC - ambientC);
        double deltaTempC = (lossMw * dt) / _properties.SecondaryHeatCapacityMjPerC;
        UpdateTemperature(TemperatureC - deltaTempC);
    }

    /// <summary>
    /// Computes the current steam mass flow rate in kg/s. Returns <c>0.0</c> when frozen.
    /// </summary>
    /// <returns>The non-negative steam mass flow rate in kg/s.</returns>
    public double GetSteamMassFlowKgPerSec()
    {
        if (IsFrozen)
        {
            return 0.0;
        }

        return _properties.SteamMassFlowKgPerSecPerC
            * Math.Max(0.0, TemperatureC - _properties.SteamBoilingTemperatureC);
    }

    private void UpdateTemperature(double newTemperatureC)
    {
        TemperatureC = MathUtil.Clamp(newTemperatureC, _properties.MinTemperatureC, _properties.MaxTemperatureC);

        if (!IsFrozen && TemperatureC < _properties.SecondaryFreezeTemperatureC)
        {
            IsFrozen = true;
        }
        else if (IsFrozen && TemperatureC > _properties.SecondaryThawTemperatureC)
        {
            IsFrozen = false;
        }
    }

    private static void ValidateNonNegativePower(double value, string paramName)
    {
        ValidateFinite(value, paramName);
        ArgumentOutOfRangeException.ThrowIfNegative(value, paramName);
    }

    private static void ValidateFinite(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"{paramName} must be a finite number.");
        }
    }
}