namespace BorealIceworks.Core.Power;

/// <summary>
/// Immutable, validated physical parameters for steam condensation, turbine power extraction,
/// and electrical generation (D7, D27).
/// </summary>
public sealed record PowerConversionProperties
{
    internal const double KelvinOffset = 273.15;
    private const double AbsoluteZeroC = -KelvinOffset;

    /// <summary>
    /// Initializes a new validated instance of the <see cref="PowerConversionProperties"/> record.
    /// </summary>
    /// <param name="steamLatentHeatMjPerKg">Latent heat of steam condensation in MJ/kg.</param>
    /// <param name="condenserCoolingWaterTemperatureC">Condenser cooling water temperature in °C (must be above -273.15 °C).</param>
    /// <param name="turbineEfficiencyRatio">Turbine efficiency factor applied to Carnot efficiency in (0, 1].</param>
    /// <param name="turbineMaxRpm">Maximum turbine speed in revolutions per minute.</param>
    /// <param name="turbineRatedPowerMw">Rated turbine mechanical power corresponding to maximum RPM in MW.</param>
    /// <param name="generatorEfficiencyRatio">Generator electrical conversion efficiency in (0, 1].</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when any parameter is non-finite or outside its valid physical range.
    /// </exception>
    public PowerConversionProperties(
        double steamLatentHeatMjPerKg,
        double condenserCoolingWaterTemperatureC,
        double turbineEfficiencyRatio,
        double turbineMaxRpm,
        double turbineRatedPowerMw,
        double generatorEfficiencyRatio)
    {
        ThrowIfNotFinite(steamLatentHeatMjPerKg, nameof(steamLatentHeatMjPerKg));
        ThrowIfNotFinite(condenserCoolingWaterTemperatureC, nameof(condenserCoolingWaterTemperatureC));
        ThrowIfNotFinite(turbineEfficiencyRatio, nameof(turbineEfficiencyRatio));
        ThrowIfNotFinite(turbineMaxRpm, nameof(turbineMaxRpm));
        ThrowIfNotFinite(turbineRatedPowerMw, nameof(turbineRatedPowerMw));
        ThrowIfNotFinite(generatorEfficiencyRatio, nameof(generatorEfficiencyRatio));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(steamLatentHeatMjPerKg);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(condenserCoolingWaterTemperatureC, AbsoluteZeroC);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(turbineEfficiencyRatio);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(turbineEfficiencyRatio, 1.0);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(turbineMaxRpm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(turbineRatedPowerMw);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(generatorEfficiencyRatio);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(generatorEfficiencyRatio, 1.0);

        SteamLatentHeatMjPerKg = steamLatentHeatMjPerKg;
        CondenserCoolingWaterTemperatureC = condenserCoolingWaterTemperatureC;
        TurbineEfficiencyRatio = turbineEfficiencyRatio;
        TurbineMaxRpm = turbineMaxRpm;
        TurbineRatedPowerMw = turbineRatedPowerMw;
        GeneratorEfficiencyRatio = generatorEfficiencyRatio;
    }

    /// <summary>
    /// Gets the latent heat of steam condensation in MJ/kg.
    /// </summary>
    public double SteamLatentHeatMjPerKg { get; }

    /// <summary>
    /// Gets the condenser cooling water temperature in °C.
    /// </summary>
    public double CondenserCoolingWaterTemperatureC { get; }

    /// <summary>
    /// Gets the turbine efficiency factor applied to Carnot efficiency in (0, 1].
    /// </summary>
    public double TurbineEfficiencyRatio { get; }

    /// <summary>
    /// Gets the maximum turbine rotational speed in revolutions per minute.
    /// </summary>
    public double TurbineMaxRpm { get; }

    /// <summary>
    /// Gets the rated turbine mechanical power corresponding to maximum RPM in MW.
    /// </summary>
    public double TurbineRatedPowerMw { get; }

    /// <summary>
    /// Gets the generator electrical conversion efficiency in (0, 1].
    /// </summary>
    public double GeneratorEfficiencyRatio { get; }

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