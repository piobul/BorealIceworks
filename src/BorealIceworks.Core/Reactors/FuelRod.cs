using BorealIceworks.Core.Fuels;

namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Represents a single reactor fuel rod tracking temperature, energy-based fuel burnup, and accumulated radioactive waste (D2, D22).
/// </summary>
public sealed class FuelRod
{
    private readonly FuelRodProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="FuelRod"/> class.
    /// </summary>
    /// <param name="fuel">The nuclear fuel batch loaded into this rod.</param>
    /// <param name="properties">The thermal properties and temperature bounds for this rod.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="fuel"/> or <paramref name="properties"/> is <see langword="null"/>.
    /// </exception>
    public FuelRod(Fuel fuel, FuelRodProperties properties)
    {
        ArgumentNullException.ThrowIfNull(fuel);
        ArgumentNullException.ThrowIfNull(properties);

        Fuel = fuel;
        _properties = properties;
        TemperatureC = properties.InitialTemperatureC;
    }

    /// <summary>
    /// Gets the fuel batch loaded into this rod.
    /// </summary>
    public Fuel Fuel { get; }

    /// <summary>
    /// Gets the current rod temperature in degrees Celsius.
    /// </summary>
    public double TemperatureC { get; private set; }

    /// <summary>
    /// Gets the remaining fuel mass fraction in the interval [0, 1], returning <c>0.0</c> when initial fuel mass is zero.
    /// </summary>
    public double RemainingFuelRatio => Fuel.InitialMassKg == 0.0 ? 0.0 : Fuel.MassKg / Fuel.InitialMassKg;

    /// <summary>
    /// Gets the cumulative radioactive waste produced inside this rod, or <see langword="null"/> before the first burn that produces waste.
    /// </summary>
    public RadioactiveWaste? AccumulatedWaste { get; private set; }

    /// <summary>
    /// Increases the rod temperature based on applied thermal flux power over the fixed simulation step, clamped to the configured bounds.
    /// Non-positive inputs perform no change.
    /// </summary>
    /// <param name="fluxPowerMw">The thermal heating power in megawatts.</param>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in simulation seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="fluxPowerMw"/> or <paramref name="fixedDtSeconds"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public void Heat(double fluxPowerMw, double fixedDtSeconds)
    {
        ThrowIfNotFinite(fluxPowerMw, nameof(fluxPowerMw));
        ThrowIfNotFinite(fixedDtSeconds, nameof(fixedDtSeconds));

        if (fluxPowerMw <= 0.0 || fixedDtSeconds <= 0.0)
        {
            return;
        }

        double nextTemperatureC = TemperatureC + fluxPowerMw * fixedDtSeconds / _properties.HeatCapacityMjPerC;
        TemperatureC = Math.Clamp(nextTemperatureC, _properties.MinTemperatureC, _properties.MaxTemperatureC);
    }

    /// <summary>
    /// Decreases the rod temperature based on removed thermal power over the fixed simulation step, clamped to the configured bounds.
    /// Non-positive inputs perform no change.
    /// </summary>
    /// <param name="removedHeatMw">The removed cooling power in megawatts.</param>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in simulation seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="removedHeatMw"/> or <paramref name="fixedDtSeconds"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public void Cool(double removedHeatMw, double fixedDtSeconds)
    {
        ThrowIfNotFinite(removedHeatMw, nameof(removedHeatMw));
        ThrowIfNotFinite(fixedDtSeconds, nameof(fixedDtSeconds));

        if (removedHeatMw <= 0.0 || fixedDtSeconds <= 0.0)
        {
            return;
        }

        double nextTemperatureC = TemperatureC - removedHeatMw * fixedDtSeconds / _properties.HeatCapacityMjPerC;
        TemperatureC = Math.Clamp(nextTemperatureC, _properties.MinTemperatureC, _properties.MaxTemperatureC);
    }

    /// <summary>
    /// Consumes fuel proportional to thermal energy output (<c>powerMw * fixedDtSeconds / EnergyMjPerKg</c>) and accumulates the resulting radioactive waste.
    /// Non-positive inputs perform no change.
    /// </summary>
    /// <param name="powerMw">The thermal power produced during the step in megawatts.</param>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in simulation seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="powerMw"/> or <paramref name="fixedDtSeconds"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public void Burn(double powerMw, double fixedDtSeconds)
    {
        ThrowIfNotFinite(powerMw, nameof(powerMw));
        ThrowIfNotFinite(fixedDtSeconds, nameof(fixedDtSeconds));

        if (powerMw <= 0.0 || fixedDtSeconds <= 0.0)
        {
            return;
        }

        double requestedMassKg = powerMw * fixedDtSeconds / Fuel.EnergyMjPerKg;
        RadioactiveWaste producedWaste = Fuel.Consume(requestedMassKg);

        if (producedWaste.MassKg == 0.0 && producedWaste.InitialActivityBq == 0.0)
        {
            return;
        }

        AccumulatedWaste = AccumulatedWaste is null
            ? producedWaste
            : AccumulatedWaste.Combine(producedWaste);
    }

    private static void ThrowIfNotFinite(double value, string paramName)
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