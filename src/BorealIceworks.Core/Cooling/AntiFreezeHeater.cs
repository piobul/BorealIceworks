using BorealIceworks.Core.Power;

namespace BorealIceworks.Core.Cooling;

/// <summary>
/// Electrical anti-freeze heater that warms secondary loop pipelines proportionally to allocated power (D9, D26).
/// </summary>
public sealed class AntiFreezeHeater : IPowerConsumer
{
    private readonly CoolingProperties _properties;
    private double _allocatedPowerMw;

    /// <summary>
    /// Initializes a new instance of the <see cref="AntiFreezeHeater"/> class.
    /// </summary>
    /// <param name="name">The display name of the heater.</param>
    /// <param name="properties">The validated cooling properties.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="properties"/> is <see langword="null"/>.</exception>
    public AntiFreezeHeater(string name, CoolingProperties properties)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(properties);

        Name = name;
        _properties = properties;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public int Priority => _properties.AntiFreezeHeaterPriority;

    /// <summary>
    /// Gets a value indicating whether the heater is enabled.
    /// </summary>
    public bool IsEnabled { get; private set; }

    /// <summary>
    /// Enables or disables the heater. Disabling clears any previously allocated power.
    /// </summary>
    /// <param name="enabled"><see langword="true"/> to enable; <see langword="false"/> to disable.</param>
    public void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
        if (!enabled)
        {
            _allocatedPowerMw = 0.0;
        }
    }

    /// <inheritdoc />
    public double GetRequiredPowerMw() => IsEnabled ? _properties.AntiFreezeHeaterPowerMw : 0.0;

    /// <inheritdoc />
    public double AllocatePowerMw(double availableMw)
    {
        if (!double.IsFinite(availableMw))
        {
            throw new ArgumentOutOfRangeException(
                nameof(availableMw),
                availableMw,
                "availableMw must be a finite number.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(availableMw);

        double allocated = Math.Min(GetRequiredPowerMw(), availableMw);
        _allocatedPowerMw = allocated;
        return allocated;
    }

    /// <inheritdoc />
    public IEnumerable<IPowerConsumer> GetLeaves()
    {
        yield return this;
    }

    /// <summary>
    /// Applies pipeline warming to <paramref name="loop"/> proportionally to allocated power over required power.
    /// </summary>
    /// <param name="loop">The secondary loop to warm.</param>
    /// <param name="dt">The time step duration in seconds.</param>
    public void WarmPipelines(SecondaryLoop loop, double dt)
    {
        ArgumentNullException.ThrowIfNull(loop);
        if (!double.IsFinite(dt))
        {
            throw new ArgumentOutOfRangeException(nameof(dt), dt, "dt must be a finite number.");
        }

        if (dt <= 0.0 || !IsEnabled || _allocatedPowerMw <= 0.0)
        {
            return;
        }

        double requiredMw = _properties.AntiFreezeHeaterPowerMw;
        double warmingMw = requiredMw * (_allocatedPowerMw / requiredMw);
        loop.AddHeat(warmingMw, dt);
    }
}