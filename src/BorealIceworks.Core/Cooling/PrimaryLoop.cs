using BorealIceworks.Core.Common;
using BorealIceworks.Core.Reactors;

namespace BorealIceworks.Core.Cooling;

/// <summary>
/// Represents the primary reactor coolant loop with 2 to 4 pumps (D26).
/// </summary>
public sealed class PrimaryLoop : ICoolingSystem
{
    private const int MinPumpCount = 2;
    private const int MaxPumpCount = 4;

    private readonly List<Pump> _pumps;
    private readonly CoolingProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="PrimaryLoop"/> class.
    /// </summary>
    /// <param name="pumps">The collection of pumps installed in the primary loop (2 to 4 required).</param>
    /// <param name="properties">The validated cooling properties.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="pumps"/> or <paramref name="properties"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="pumps"/> does not contain between 2 and 4 non-null pumps.
    /// </exception>
    public PrimaryLoop(IEnumerable<Pump> pumps, CoolingProperties properties)
    {
        ArgumentNullException.ThrowIfNull(pumps);
        ArgumentNullException.ThrowIfNull(properties);

        _pumps = new List<Pump>(pumps);

        if (_pumps.Count < MinPumpCount || _pumps.Count > MaxPumpCount)
        {
            throw new ArgumentException(
                $"PrimaryLoop requires between {MinPumpCount} and {MaxPumpCount} pumps.",
                nameof(pumps));
        }

        if (_pumps.Any(pump => pump is null))
        {
            throw new ArgumentException("Pump collection must not contain null elements.", nameof(pumps));
        }

        _properties = properties;
        CoolantTemperatureC = _properties.PrimaryInitialTemperatureC;
    }

    /// <summary>
    /// Gets the read-only list of pumps installed in the primary loop.
    /// </summary>
    public IReadOnlyList<Pump> Pumps => _pumps.AsReadOnly();

    /// <summary>
    /// Gets the current coolant temperature in degrees Celsius.
    /// </summary>
    public double CoolantTemperatureC { get; private set; }

    /// <summary>
    /// Computes the heat removed from the reactor core based on average effective pump flow and temperature
    /// difference, heating the primary coolant via explicit Euler without mutating the core temperature.
    /// </summary>
    /// <param name="core">The reactor core.</param>
    /// <param name="amountMw">The maximum requested thermal power removal in MW.</param>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in seconds.</param>
    /// <returns>The thermal power removed in MW, or <c>0.0</c> when <paramref name="fixedDtSeconds"/> &lt;= 0.</returns>
    public double RemoveHeat(ReactorCore core, double amountMw, double fixedDtSeconds)
    {
        ArgumentNullException.ThrowIfNull(core);
        ValidateNonNegativePower(amountMw, nameof(amountMw));
        ValidateFinite(fixedDtSeconds, nameof(fixedDtSeconds));

        if (fixedDtSeconds <= 0.0 || amountMw == 0.0)
        {
            return 0.0;
        }

        double averageFlow = GetAverageEffectiveFlowRatio();
        double deltaT = Math.Max(0.0, core.CoreTemperatureC - CoolantTemperatureC);
        double maxRemovableMw = _properties.PrimaryHeatTransferMwPerC * averageFlow * deltaT;
        double removedMw = Math.Min(amountMw, maxRemovableMw);

        double deltaTempC = (removedMw * fixedDtSeconds) / _properties.PrimaryHeatCapacityMjPerC;
        CoolantTemperatureC = MathUtil.Clamp(
            CoolantTemperatureC + deltaTempC,
            _properties.MinTemperatureC,
            _properties.MaxTemperatureC);

        return removedMw;
    }

    /// <summary>
    /// Releases thermal power from the primary coolant via explicit Euler cooling.
    /// </summary>
    /// <param name="heatMw">The non-negative thermal power released in MW.</param>
    /// <param name="dt">The time step duration in seconds.</param>
    public void ReleaseHeat(double heatMw, double dt)
    {
        ValidateNonNegativePower(heatMw, nameof(heatMw));
        ValidateFinite(dt, nameof(dt));

        if (dt <= 0.0 || heatMw == 0.0)
        {
            return;
        }

        double deltaTempC = (heatMw * dt) / _properties.PrimaryHeatCapacityMjPerC;
        CoolantTemperatureC = MathUtil.Clamp(
            CoolantTemperatureC - deltaTempC,
            _properties.MinTemperatureC,
            _properties.MaxTemperatureC);
    }

    private double GetAverageEffectiveFlowRatio()
    {
        double sum = 0.0;
        for (int i = 0; i < _pumps.Count; i++)
        {
            sum += _pumps[i].EffectiveFlowRatio;
        }

        return sum / _pumps.Count;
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