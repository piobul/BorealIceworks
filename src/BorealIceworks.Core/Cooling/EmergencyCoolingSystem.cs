using BorealIceworks.Core.Reactors;

namespace BorealIceworks.Core.Cooling;

/// <summary>
/// Represents the emergency core cooling system (ECCS) with 2 pumps and a finite water reserve (D26).
/// </summary>
public sealed class EmergencyCoolingSystem : ICoolingSystem, ISafetySystem
{
    private const int RequiredPumpCount = 2;

    private readonly List<Pump> _pumps;
    private readonly CoolingProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmergencyCoolingSystem"/> class.
    /// </summary>
    /// <param name="pumps">The two pumps installed in the ECCS.</param>
    /// <param name="properties">The validated cooling properties.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="pumps"/> or <paramref name="properties"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="pumps"/> does not contain exactly 2 non-null pumps.
    /// </exception>
    public EmergencyCoolingSystem(IEnumerable<Pump> pumps, CoolingProperties properties)
    {
        ArgumentNullException.ThrowIfNull(pumps);
        ArgumentNullException.ThrowIfNull(properties);

        _pumps = new List<Pump>(pumps);

        if (_pumps.Count != RequiredPumpCount)
        {
            throw new ArgumentException(
                $"EmergencyCoolingSystem requires exactly {RequiredPumpCount} pumps.",
                nameof(pumps));
        }

        if (_pumps.Any(pump => pump is null))
        {
            throw new ArgumentException("Pump collection must not contain null elements.", nameof(pumps));
        }

        _properties = properties;
        WaterReserveKg = _properties.EccsInitialWaterReserveKg;
    }

    /// <summary>
    /// Gets the read-only list of pumps installed in the ECCS.
    /// </summary>
    public IReadOnlyList<Pump> Pumps => _pumps.AsReadOnly();

    /// <summary>
    /// Gets the remaining cooling water reserve in kilograms.
    /// </summary>
    public double WaterReserveKg { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the ECCS is currently active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <inheritdoc />
    public bool Activate(ReactorCore core)
    {
        ArgumentNullException.ThrowIfNull(core);

        if (WaterReserveKg <= 0.0)
        {
            return false;
        }

        IsActive = true;
        return true;
    }

    /// <inheritdoc />
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Computes the heat removed by the ECCS when active without mutating the core temperature directly,
    /// consuming water from <see cref="WaterReserveKg"/> based on latent heat of vaporization.
    /// </summary>
    /// <param name="core">The reactor core.</param>
    /// <param name="amountMw">The maximum requested thermal power removal in MW.</param>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in seconds.</param>
    /// <returns>The thermal power removed in MW.</returns>
    public double RemoveHeat(ReactorCore core, double amountMw, double fixedDtSeconds)
    {
        ArgumentNullException.ThrowIfNull(core);
        if (!double.IsFinite(amountMw))
        {
            throw new ArgumentOutOfRangeException(
                nameof(amountMw),
                amountMw,
                "amountMw must be a finite number.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(amountMw);

        if (!double.IsFinite(fixedDtSeconds))
        {
            throw new ArgumentOutOfRangeException(
                nameof(fixedDtSeconds),
                fixedDtSeconds,
                "fixedDtSeconds must be a finite number.");
        }

        if (!IsActive || fixedDtSeconds <= 0.0 || amountMw == 0.0 || WaterReserveKg <= 0.0)
        {
            return 0.0;
        }

        double maxPowerByReserveMw = (WaterReserveKg * _properties.EccsLatentHeatMjPerKg) / fixedDtSeconds;
        double removedMw = Math.Min(Math.Min(amountMw, _properties.EccsMaxCoolingPowerMw), maxPowerByReserveMw);

        double waterUsedKg = (removedMw * fixedDtSeconds) / _properties.EccsLatentHeatMjPerKg;
        WaterReserveKg = Math.Max(0.0, WaterReserveKg - waterUsedKg);

        if (WaterReserveKg == 0.0)
        {
            IsActive = false;
        }

        return removedMw;
    }
}