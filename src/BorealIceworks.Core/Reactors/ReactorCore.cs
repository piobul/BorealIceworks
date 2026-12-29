using BorealIceworks.Core.Common;
using BorealIceworks.Core.Fuels;

namespace BorealIceworks.Core.Reactors;

/// <summary>
/// Represents the nuclear reactor core aggregate managing fuel rods, control rods, thermal power output,
/// fuel burnup, iodine-xenon poisoning dynamics, and spent fuel unloading (D2, D22, D23).
/// </summary>
public sealed class ReactorCore
{
    private readonly List<FuelRod> _fuelRods;
    private readonly List<ControlRod> _controlRods;
    private readonly Moderator _moderator;
    private readonly ReactorCoreProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReactorCore"/> class.
    /// </summary>
    /// <param name="fuelRods">The initial fuel rods loaded into the core (at least one required).</param>
    /// <param name="controlRods">The control rods installed in the core (at least one required).</param>
    /// <param name="moderator">The neutron moderator owned by this core.</param>
    /// <param name="properties">The validated iodine-xenon kinetics and spent fuel properties.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="fuelRods"/>, <paramref name="controlRods"/>, <paramref name="moderator"/>,
    /// or <paramref name="properties"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="fuelRods"/> or <paramref name="controlRods"/> is empty or contains a <see langword="null"/> element.
    /// </exception>
    public ReactorCore(
        IEnumerable<FuelRod> fuelRods,
        IEnumerable<ControlRod> controlRods,
        Moderator moderator,
        ReactorCoreProperties properties)
    {
        ArgumentNullException.ThrowIfNull(fuelRods);
        ArgumentNullException.ThrowIfNull(controlRods);
        ArgumentNullException.ThrowIfNull(moderator);
        ArgumentNullException.ThrowIfNull(properties);

        _fuelRods = new List<FuelRod>(fuelRods);
        _controlRods = new List<ControlRod>(controlRods);

        if (_fuelRods.Count == 0)
        {
            throw new ArgumentException("ReactorCore requires at least one fuel rod.", nameof(fuelRods));
        }

        if (_controlRods.Count == 0)
        {
            throw new ArgumentException("ReactorCore requires at least one control rod.", nameof(controlRods));
        }

        if (_fuelRods.Any(rod => rod is null))
        {
            throw new ArgumentException("Fuel rod collection must not contain null elements.", nameof(fuelRods));
        }

        if (_controlRods.Any(rod => rod is null))
        {
            throw new ArgumentException("Control rod collection must not contain null elements.", nameof(controlRods));
        }

        _moderator = moderator;
        _properties = properties;
    }

    /// <summary>
    /// Gets the read-only list of fuel rods currently in the core.
    /// </summary>
    public IReadOnlyList<FuelRod> FuelRods => _fuelRods.AsReadOnly();

    /// <summary>
    /// Gets the read-only list of control rods installed in the core.
    /// </summary>
    public IReadOnlyList<ControlRod> ControlRods => _controlRods.AsReadOnly();

    /// <summary>
    /// Gets the neutron moderator owned by this core.
    /// </summary>
    public Moderator Moderator => _moderator;

    /// <summary>
    /// Gets the normalized iodine-135 concentration ratio in [0, 1].
    /// </summary>
    public double IodineRatio { get; private set; }

    /// <summary>
    /// Gets the normalized xenon-135 poisoning concentration ratio in [0, 1].
    /// </summary>
    public double XenonRatio { get; private set; }

    /// <summary>
    /// Gets the temperature of the hottest fuel rod in degrees Celsius, or <c>0.0</c> when no fuel rods remain.
    /// </summary>
    public double CoreTemperatureC
    {
        get
        {
            if (_fuelRods.Count == 0)
            {
                return 0.0;
            }

            double maxTemperatureC = _fuelRods[0].TemperatureC;
            for (int i = 1; i < _fuelRods.Count; i++)
            {
                if (_fuelRods[i].TemperatureC > maxTemperatureC)
                {
                    maxTemperatureC = _fuelRods[i].TemperatureC;
                }
            }

            return maxTemperatureC;
        }
    }

    /// <summary>
    /// Sets all control rods to the specified absolute insertion ratio, clamped to [0, 1].
    /// </summary>
    /// <param name="levelRatio">The target insertion ratio.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="levelRatio"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public void AdjustControlRods(double levelRatio)
    {
        for (int i = 0; i < _controlRods.Count; i++)
        {
            _controlRods[i].Insert(levelRatio);
        }
    }

    /// <summary>
    /// Computes the current net moderated thermal power output of the core in megawatts (MWt),
    /// accounting for moderator efficiency, average control rod insertion, and xenon poisoning penalty.
    /// </summary>
    /// <returns>The non-negative moderated thermal power in megawatts.</returns>
    public double GetTotalThermalPowerMw()
    {
        double totalFuelPowerMw = GetTotalFuelPowerMw();
        return ComputeThermalPowerMw(totalFuelPowerMw, XenonRatio);
    }

    /// <summary>
    /// Advances the core by one fixed simulation step: distributes moderated thermal power across fuel rods
    /// for heating and burnup, then updates iodine-135 and xenon-135 concentrations via explicit Euler integration.
    /// Non-positive durations perform no change.
    /// </summary>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in simulation seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="fixedDtSeconds"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public void Tick(double fixedDtSeconds)
    {
        if (!double.IsFinite(fixedDtSeconds))
        {
            throw new ArgumentOutOfRangeException(
                nameof(fixedDtSeconds),
                fixedDtSeconds,
                "fixedDtSeconds must be a finite number.");
        }

        if (fixedDtSeconds <= 0.0)
        {
            return;
        }

        double previousIodine = IodineRatio;
        double previousXenon = XenonRatio;

        double totalFuelPowerMw = 0.0;
        double weightedXenonBuildup = 0.0;
        double[] rodFuelPowersMw = new double[_fuelRods.Count];

        for (int i = 0; i < _fuelRods.Count; i++)
        {
            double rodFuelPowerMw = _fuelRods[i].Fuel.GetThermalPowerMw();
            rodFuelPowersMw[i] = rodFuelPowerMw;
            totalFuelPowerMw += rodFuelPowerMw;
            weightedXenonBuildup += rodFuelPowerMw * _fuelRods[i].Fuel.XenonBuildupFactor;
        }

        double totalPowerMw = ComputeThermalPowerMw(totalFuelPowerMw, previousXenon);

        if (totalFuelPowerMw > 0.0)
        {
            for (int i = 0; i < _fuelRods.Count; i++)
            {
                double rodPowerMw = totalPowerMw * (rodFuelPowersMw[i] / totalFuelPowerMw);
                _fuelRods[i].Heat(rodPowerMw, fixedDtSeconds);
                _fuelRods[i].Burn(rodPowerMw, fixedDtSeconds);
            }
        }

        double relativePower = totalFuelPowerMw == 0.0 ? 0.0 : totalPowerMw / totalFuelPowerMw;
        double xenonFactor = totalFuelPowerMw == 0.0 ? 0.0 : weightedXenonBuildup / totalFuelPowerMw;

        double s = _properties.XenonSourceRatio;
        double k = _properties.XenonBurnoffBaseRatio;

        double dIodineDt = (relativePower - previousIodine) / _properties.IodineTauSeconds;
        double dXenonDt = (xenonFactor * s * previousIodine - previousXenon * (k + (1.0 - k) * relativePower))
            / _properties.XenonTauSeconds;

        IodineRatio = MathUtil.Clamp(previousIodine + dIodineDt * fixedDtSeconds, 0.0, 1.0);
        XenonRatio = MathUtil.Clamp(previousXenon + dXenonDt * fixedDtSeconds, 0.0, 1.0);
    }

    /// <summary>
    /// Cools all fuel rods evenly by distributing <paramref name="removedHeatMw"/> across them.
    /// Non-positive inputs perform no change.
    /// </summary>
    /// <param name="removedHeatMw">The total thermal cooling power to remove in megawatts.</param>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in simulation seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="removedHeatMw"/> or <paramref name="fixedDtSeconds"/> is <see cref="double.NaN"/> or infinite.
    /// </exception>
    public void Cool(double removedHeatMw, double fixedDtSeconds)
    {
        if (!double.IsFinite(removedHeatMw))
        {
            throw new ArgumentOutOfRangeException(
                nameof(removedHeatMw),
                removedHeatMw,
                "removedHeatMw must be a finite number.");
        }

        if (!double.IsFinite(fixedDtSeconds))
        {
            throw new ArgumentOutOfRangeException(
                nameof(fixedDtSeconds),
                fixedDtSeconds,
                "fixedDtSeconds must be a finite number.");
        }

        if (removedHeatMw <= 0.0 || fixedDtSeconds <= 0.0 || _fuelRods.Count == 0)
        {
            return;
        }

        double perRodHeatMw = removedHeatMw / _fuelRods.Count;
        for (int i = 0; i < _fuelRods.Count; i++)
        {
            _fuelRods[i].Cool(perRodHeatMw, fixedDtSeconds);
        }
    }

    /// <summary>
    /// Immediately inserts all control rods to the fully inserted position (<c>1.0</c>).
    /// </summary>
    public void Scram()
    {
        AdjustControlRods(1.0);
    }

    /// <summary>
    /// Removes all fuel rods whose <see cref="FuelRod.RemainingFuelRatio"/> is less than or equal to the configured spent threshold
    /// and returns their non-empty accumulated radioactive waste.
    /// </summary>
    /// <returns>A read-only list of accumulated <see cref="RadioactiveWaste"/> from unloaded spent rods.</returns>
    public IReadOnlyList<RadioactiveWaste> UnloadSpentRods()
    {
        var unloadedWaste = new List<RadioactiveWaste>();

        for (int i = _fuelRods.Count - 1; i >= 0; i--)
        {
            FuelRod rod = _fuelRods[i];
            if (rod.RemainingFuelRatio <= _properties.SpentFuelRatio)
            {
                _fuelRods.RemoveAt(i);
                if (rod.AccumulatedWaste is not null)
                {
                    unloadedWaste.Add(rod.AccumulatedWaste);
                }
            }
        }

        return unloadedWaste;
    }

    private double GetTotalFuelPowerMw()
    {
        double total = 0.0;
        for (int i = 0; i < _fuelRods.Count; i++)
        {
            total += _fuelRods[i].Fuel.GetThermalPowerMw();
        }

        return total;
    }

    private double GetAverageInsertionRatio()
    {
        double sum = 0.0;
        for (int i = 0; i < _controlRods.Count; i++)
        {
            sum += _controlRods[i].InsertionRatio;
        }

        return sum / _controlRods.Count;
    }

    private double ComputeThermalPowerMw(double totalFuelPowerMw, double xenonRatio)
    {
        double moderatedFuelPowerMw = _moderator.Moderate(totalFuelPowerMw);
        double averageInsertion = GetAverageInsertionRatio();
        double rawPowerMw = moderatedFuelPowerMw
            * (1.0 - averageInsertion)
            * (1.0 - _properties.XenonMaxPowerPenalty * xenonRatio);

        return Math.Max(0.0, rawPowerMw);
    }
}