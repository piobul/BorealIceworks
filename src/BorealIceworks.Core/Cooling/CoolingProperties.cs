namespace BorealIceworks.Core.Cooling;

/// <summary>
/// Immutable, validated physical parameters for cooling and safety loops (D7, D26).
/// </summary>
public sealed record CoolingProperties
{
    /// <summary>
    /// Initializes a new validated instance of the <see cref="CoolingProperties"/> record.
    /// </summary>
    /// <param name="primaryHeatTransferMwPerC">Primary loop heat transfer coefficient in MW/°C.</param>
    /// <param name="primaryHeatCapacityMjPerC">Primary loop coolant heat capacity in MJ/°C.</param>
    /// <param name="primaryInitialTemperatureC">Initial primary loop coolant temperature in °C.</param>
    /// <param name="steamGeneratorHeatTransferMwPerC">Steam generator heat transfer coefficient in MW/°C.</param>
    /// <param name="secondaryHeatCapacityMjPerC">Secondary loop heat capacity in MJ/°C.</param>
    /// <param name="secondaryInitialTemperatureC">Initial secondary loop temperature in °C.</param>
    /// <param name="secondaryAmbientLossMwPerC">Secondary loop ambient heat loss coefficient in MW/°C.</param>
    /// <param name="secondaryFreezeTemperatureC">Temperature below which the secondary loop freezes in °C.</param>
    /// <param name="secondaryThawTemperatureC">Temperature above which a frozen secondary loop thaws in °C.</param>
    /// <param name="steamMassFlowKgPerSecPerC">Steam generation coefficient per degree above boiling in kg/s/°C.</param>
    /// <param name="steamBoilingTemperatureC">Boiling threshold temperature for steam generation in °C.</param>
    /// <param name="antiFreezeHeaterPowerMw">Anti-freeze heater nominal power consumption and heating in MW.</param>
    /// <param name="antiFreezeHeaterPriority">Anti-freeze heater load-shedding priority.</param>
    /// <param name="eccsMaxCoolingPowerMw">Maximum emergency cooling power extraction in MW.</param>
    /// <param name="eccsInitialWaterReserveKg">Initial ECCS water reserve in kg.</param>
    /// <param name="eccsLatentHeatMjPerKg">Latent heat of vaporization for ECCS water consumption in MJ/kg.</param>
    /// <param name="minTemperatureC">Lower temperature clamp bound for cooling loops in °C.</param>
    /// <param name="maxTemperatureC">Upper temperature clamp bound for cooling loops in °C.</param>
    public CoolingProperties(
        double primaryHeatTransferMwPerC,
        double primaryHeatCapacityMjPerC,
        double primaryInitialTemperatureC,
        double steamGeneratorHeatTransferMwPerC,
        double secondaryHeatCapacityMjPerC,
        double secondaryInitialTemperatureC,
        double secondaryAmbientLossMwPerC,
        double secondaryFreezeTemperatureC,
        double secondaryThawTemperatureC,
        double steamMassFlowKgPerSecPerC,
        double steamBoilingTemperatureC,
        double antiFreezeHeaterPowerMw,
        int antiFreezeHeaterPriority,
        double eccsMaxCoolingPowerMw,
        double eccsInitialWaterReserveKg,
        double eccsLatentHeatMjPerKg,
        double minTemperatureC,
        double maxTemperatureC)
    {
        ThrowIfNotFinite(primaryHeatTransferMwPerC, nameof(primaryHeatTransferMwPerC));
        ThrowIfNotFinite(primaryHeatCapacityMjPerC, nameof(primaryHeatCapacityMjPerC));
        ThrowIfNotFinite(primaryInitialTemperatureC, nameof(primaryInitialTemperatureC));
        ThrowIfNotFinite(steamGeneratorHeatTransferMwPerC, nameof(steamGeneratorHeatTransferMwPerC));
        ThrowIfNotFinite(secondaryHeatCapacityMjPerC, nameof(secondaryHeatCapacityMjPerC));
        ThrowIfNotFinite(secondaryInitialTemperatureC, nameof(secondaryInitialTemperatureC));
        ThrowIfNotFinite(secondaryAmbientLossMwPerC, nameof(secondaryAmbientLossMwPerC));
        ThrowIfNotFinite(secondaryFreezeTemperatureC, nameof(secondaryFreezeTemperatureC));
        ThrowIfNotFinite(secondaryThawTemperatureC, nameof(secondaryThawTemperatureC));
        ThrowIfNotFinite(steamMassFlowKgPerSecPerC, nameof(steamMassFlowKgPerSecPerC));
        ThrowIfNotFinite(steamBoilingTemperatureC, nameof(steamBoilingTemperatureC));
        ThrowIfNotFinite(antiFreezeHeaterPowerMw, nameof(antiFreezeHeaterPowerMw));
        ThrowIfNotFinite(eccsMaxCoolingPowerMw, nameof(eccsMaxCoolingPowerMw));
        ThrowIfNotFinite(eccsInitialWaterReserveKg, nameof(eccsInitialWaterReserveKg));
        ThrowIfNotFinite(eccsLatentHeatMjPerKg, nameof(eccsLatentHeatMjPerKg));
        ThrowIfNotFinite(minTemperatureC, nameof(minTemperatureC));
        ThrowIfNotFinite(maxTemperatureC, nameof(maxTemperatureC));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(primaryHeatTransferMwPerC);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(primaryHeatCapacityMjPerC);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(steamGeneratorHeatTransferMwPerC);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(secondaryHeatCapacityMjPerC);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(secondaryAmbientLossMwPerC);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(steamMassFlowKgPerSecPerC);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(antiFreezeHeaterPowerMw);
        ArgumentOutOfRangeException.ThrowIfNegative(antiFreezeHeaterPriority);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(eccsMaxCoolingPowerMw);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(eccsInitialWaterReserveKg);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(eccsLatentHeatMjPerKg);

        if (minTemperatureC >= maxTemperatureC)
        {
            throw new ArgumentException(
                "minTemperatureC must be less than maxTemperatureC.",
                nameof(minTemperatureC));
        }

        if (primaryInitialTemperatureC < minTemperatureC || primaryInitialTemperatureC > maxTemperatureC)
        {
            throw new ArgumentOutOfRangeException(
                nameof(primaryInitialTemperatureC),
                primaryInitialTemperatureC,
                "primaryInitialTemperatureC must lie within [minTemperatureC, maxTemperatureC].");
        }

        if (secondaryInitialTemperatureC < minTemperatureC || secondaryInitialTemperatureC > maxTemperatureC)
        {
            throw new ArgumentOutOfRangeException(
                nameof(secondaryInitialTemperatureC),
                secondaryInitialTemperatureC,
                "secondaryInitialTemperatureC must lie within [minTemperatureC, maxTemperatureC].");
        }

        if (secondaryFreezeTemperatureC >= secondaryThawTemperatureC)
        {
            throw new ArgumentException(
                "secondaryFreezeTemperatureC must be less than secondaryThawTemperatureC.",
                nameof(secondaryFreezeTemperatureC));
        }

        PrimaryHeatTransferMwPerC = primaryHeatTransferMwPerC;
        PrimaryHeatCapacityMjPerC = primaryHeatCapacityMjPerC;
        PrimaryInitialTemperatureC = primaryInitialTemperatureC;
        SteamGeneratorHeatTransferMwPerC = steamGeneratorHeatTransferMwPerC;
        SecondaryHeatCapacityMjPerC = secondaryHeatCapacityMjPerC;
        SecondaryInitialTemperatureC = secondaryInitialTemperatureC;
        SecondaryAmbientLossMwPerC = secondaryAmbientLossMwPerC;
        SecondaryFreezeTemperatureC = secondaryFreezeTemperatureC;
        SecondaryThawTemperatureC = secondaryThawTemperatureC;
        SteamMassFlowKgPerSecPerC = steamMassFlowKgPerSecPerC;
        SteamBoilingTemperatureC = steamBoilingTemperatureC;
        AntiFreezeHeaterPowerMw = antiFreezeHeaterPowerMw;
        AntiFreezeHeaterPriority = antiFreezeHeaterPriority;
        EccsMaxCoolingPowerMw = eccsMaxCoolingPowerMw;
        EccsInitialWaterReserveKg = eccsInitialWaterReserveKg;
        EccsLatentHeatMjPerKg = eccsLatentHeatMjPerKg;
        MinTemperatureC = minTemperatureC;
        MaxTemperatureC = maxTemperatureC;
    }

    /// <summary>
    /// Gets the primary loop heat transfer coefficient in MW/°C.
    /// </summary>
    public double PrimaryHeatTransferMwPerC { get; }

    /// <summary>
    /// Gets the primary loop coolant heat capacity in MJ/°C.
    /// </summary>
    public double PrimaryHeatCapacityMjPerC { get; }

    /// <summary>
    /// Gets the initial primary loop coolant temperature in °C.
    /// </summary>
    public double PrimaryInitialTemperatureC { get; }

    /// <summary>
    /// Gets the steam generator heat transfer coefficient in MW/°C.
    /// </summary>
    public double SteamGeneratorHeatTransferMwPerC { get; }

    /// <summary>
    /// Gets the secondary loop heat capacity in MJ/°C.
    /// </summary>
    public double SecondaryHeatCapacityMjPerC { get; }

    /// <summary>
    /// Gets the initial secondary loop temperature in °C.
    /// </summary>
    public double SecondaryInitialTemperatureC { get; }

    /// <summary>
    /// Gets the secondary loop ambient heat loss coefficient in MW/°C.
    /// </summary>
    public double SecondaryAmbientLossMwPerC { get; }

    /// <summary>
    /// Gets the temperature below which the secondary loop freezes in °C.
    /// </summary>
    public double SecondaryFreezeTemperatureC { get; }

    /// <summary>
    /// Gets the temperature above which a frozen secondary loop thaws in °C.
    /// </summary>
    public double SecondaryThawTemperatureC { get; }

    /// <summary>
    /// Gets the steam generation coefficient per degree above boiling in kg/s/°C.
    /// </summary>
    public double SteamMassFlowKgPerSecPerC { get; }

    /// <summary>
    /// Gets the boiling threshold temperature for steam generation in °C.
    /// </summary>
    public double SteamBoilingTemperatureC { get; }

    /// <summary>
    /// Gets the anti-freeze heater nominal power consumption and heating in MW.
    /// </summary>
    public double AntiFreezeHeaterPowerMw { get; }

    /// <summary>
    /// Gets the anti-freeze heater load-shedding priority.
    /// </summary>
    public int AntiFreezeHeaterPriority { get; }

    /// <summary>
    /// Gets the maximum emergency cooling power extraction in MW.
    /// </summary>
    public double EccsMaxCoolingPowerMw { get; }

    /// <summary>
    /// Gets the initial ECCS water reserve in kg.
    /// </summary>
    public double EccsInitialWaterReserveKg { get; }

    /// <summary>
    /// Gets the latent heat of vaporization for ECCS water consumption in MJ/kg.
    /// </summary>
    public double EccsLatentHeatMjPerKg { get; }

    /// <summary>
    /// Gets the lower temperature clamp bound for cooling loops in °C.
    /// </summary>
    public double MinTemperatureC { get; }

    /// <summary>
    /// Gets the upper temperature clamp bound for cooling loops in °C.
    /// </summary>
    public double MaxTemperatureC { get; }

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