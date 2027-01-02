namespace BorealIceworks.Core.Power;

/// <summary>
/// Electrical leaf consumer representing the icebreaker's propulsion motor (D9, D28).
/// </summary>
public sealed class PropulsionMotor : IPowerConsumer
{
    private readonly PowerGridProperties _properties;
    private double _requiredPowerMw;

    /// <summary>
    /// Initializes a new instance of the <see cref="PropulsionMotor"/> class.
    /// </summary>
    /// <param name="name">The display identifier of the propulsion motor.</param>
    /// <param name="properties">The validated power grid properties.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="properties"/> is <see langword="null"/>.</exception>
    public PropulsionMotor(string name, PowerGridProperties properties)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(properties);

        Name = name;
        _properties = properties;
        _requiredPowerMw = properties.PropulsionMotorDefaultDemandMw;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public int Priority => _properties.PropulsionMotorPriority;

    /// <summary>
    /// Gets the electrical power currently allocated to the motor in megawatts.
    /// </summary>
    public double AllocatedPowerMw { get; private set; }

    /// <summary>
    /// Sets the requested propulsion power demand in megawatts.
    /// </summary>
    /// <param name="demandMw">The non-negative finite power demand in megawatts.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="demandMw"/> is <see cref="double.NaN"/>, infinite, or negative.
    /// </exception>
    public void SetDemandMw(double demandMw)
    {
        if (!double.IsFinite(demandMw))
        {
            throw new ArgumentOutOfRangeException(
                nameof(demandMw),
                demandMw,
                "demandMw must be a finite number.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(demandMw);

        _requiredPowerMw = demandMw;
        AllocatedPowerMw = Math.Min(AllocatedPowerMw, demandMw);
    }

    /// <inheritdoc />
    public double GetRequiredPowerMw() => _requiredPowerMw;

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

        double allocated = Math.Min(_requiredPowerMw, availableMw);
        AllocatedPowerMw = allocated;
        return allocated;
    }

    /// <inheritdoc />
    public IEnumerable<IPowerConsumer> GetLeaves()
    {
        yield return this;
    }
}