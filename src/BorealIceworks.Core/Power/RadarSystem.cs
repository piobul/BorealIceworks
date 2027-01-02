namespace BorealIceworks.Core.Power;

/// <summary>
/// Electrical leaf consumer representing the ship's radar and sonar subsystem (D9, D28).
/// </summary>
public sealed class RadarSystem : IPowerConsumer
{
    private readonly PowerGridProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="RadarSystem"/> class.
    /// </summary>
    /// <param name="name">The display identifier of the radar system.</param>
    /// <param name="properties">The validated power grid properties.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="properties"/> is <see langword="null"/>.</exception>
    public RadarSystem(string name, PowerGridProperties properties)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(properties);

        Name = name;
        _properties = properties;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public int Priority => _properties.RadarPriority;

    /// <summary>
    /// Gets a value indicating whether high-power active scanning is enabled.
    /// </summary>
    public bool ActiveScanEnabled { get; private set; }

    /// <summary>
    /// Gets the electrical power currently allocated to the radar system in megawatts.
    /// </summary>
    public double AllocatedPowerMw { get; private set; }

    /// <summary>
    /// Enables or disables high-power active scanning.
    /// </summary>
    /// <param name="enabled"><see langword="true"/> to enable active scan; <see langword="false"/> for passive operation.</param>
    public void SetActiveScan(bool enabled)
    {
        ActiveScanEnabled = enabled;
        AllocatedPowerMw = Math.Min(AllocatedPowerMw, GetRequiredPowerMw());
    }

    /// <inheritdoc />
    public double GetRequiredPowerMw() =>
        ActiveScanEnabled ? _properties.RadarActiveScanPowerMw : _properties.RadarBasePowerMw;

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
        AllocatedPowerMw = allocated;
        return allocated;
    }

    /// <inheritdoc />
    public IEnumerable<IPowerConsumer> GetLeaves()
    {
        yield return this;
    }
}