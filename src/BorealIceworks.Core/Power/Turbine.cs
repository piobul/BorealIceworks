using BorealIceworks.Core.Common;
using BorealIceworks.Core.Cooling;

namespace BorealIceworks.Core.Power;

/// <summary>
/// Converts steam heat extracted from the secondary loop into mechanical power and rotational speed (D27).
/// </summary>
public sealed class Turbine
{
    private readonly Condenser _condenser;
    private readonly PowerConversionProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="Turbine"/> class.
    /// </summary>
    /// <param name="condenser">The condenser receiving steam from the turbine.</param>
    /// <param name="properties">The validated power conversion properties.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="condenser"/> or <paramref name="properties"/> is <see langword="null"/>.
    /// </exception>
    public Turbine(Condenser condenser, PowerConversionProperties properties)
    {
        ArgumentNullException.ThrowIfNull(condenser);
        ArgumentNullException.ThrowIfNull(properties);

        _condenser = condenser;
        _properties = properties;
    }

    /// <summary>
    /// Gets the current turbine rotational speed in revolutions per minute.
    /// </summary>
    public double Rpm { get; private set; }

    /// <summary>
    /// Gets the current mechanical power output in MW.
    /// </summary>
    public double MechanicalPowerMw { get; private set; }

    /// <summary>
    /// Advances the turbine for one fixed step by extracting steam heat from <paramref name="loop"/>
    /// using Carnot-bounded efficiency. Non-positive <paramref name="dt"/> leaves state unchanged and returns <c>0.0</c>.
    /// </summary>
    /// <param name="loop">The secondary steam loop supplying steam.</param>
    /// <param name="canFlow">Whether steam is permitted to flow through the turbine.</param>
    /// <param name="dt">The time step duration in simulation seconds.</param>
    /// <returns>The mechanical power produced in MW.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="loop"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="dt"/> is non-finite.</exception>
    public double Spin(SecondaryLoop loop, bool canFlow, double dt)
    {
        ArgumentNullException.ThrowIfNull(loop);

        if (!double.IsFinite(dt))
        {
            throw new ArgumentOutOfRangeException(nameof(dt), dt, "dt must be a finite number.");
        }

        if (dt <= 0.0)
        {
            return 0.0;
        }

        if (!canFlow || loop.IsFrozen)
        {
            MechanicalPowerMw = 0.0;
            Rpm = 0.0;
            return 0.0;
        }

        double steamFlowKgPerSec = loop.GetSteamMassFlowKgPerSec();
        if (steamFlowKgPerSec <= 0.0)
        {
            MechanicalPowerMw = 0.0;
            Rpm = 0.0;
            return 0.0;
        }

        double loopTemperatureK = loop.TemperatureC + PowerConversionProperties.KelvinOffset;
        double heatMw = _condenser.Condense(steamFlowKgPerSec, dt);
        if (heatMw <= 0.0)
        {
            MechanicalPowerMw = 0.0;
            Rpm = 0.0;
            return 0.0;
        }

        loop.RemoveHeat(heatMw, dt);

        double coolingWaterTemperatureK = _condenser.CoolingWaterTemperatureC + PowerConversionProperties.KelvinOffset;
        double carnotEfficiency = loopTemperatureK <= 0.0
            ? 0.0
            : MathUtil.Clamp(1.0 - (coolingWaterTemperatureK / loopTemperatureK), 0.0, 1.0);
        double mechanicalPowerMw = heatMw * carnotEfficiency * _properties.TurbineEfficiencyRatio;
        double rpm = _properties.TurbineMaxRpm
            * MathUtil.Clamp(mechanicalPowerMw / _properties.TurbineRatedPowerMw, 0.0, 1.0);

        MechanicalPowerMw = mechanicalPowerMw;
        Rpm = rpm;
        return mechanicalPowerMw;
    }
}