namespace BorealIceworks.Core.Power;

/// <summary>
/// Converts mechanical power from the turbine into electrical power output in MWe (D27).
/// </summary>
public sealed class Generator
{
    private readonly Turbine _turbine;
    private readonly PowerConversionProperties _properties;

    /// <summary>
    /// Initializes a new instance of the <see cref="Generator"/> class.
    /// </summary>
    /// <param name="turbine">The turbine driving this generator.</param>
    /// <param name="properties">The validated power conversion properties.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="turbine"/> or <paramref name="properties"/> is <see langword="null"/>.
    /// </exception>
    public Generator(Turbine turbine, PowerConversionProperties properties)
    {
        ArgumentNullException.ThrowIfNull(turbine);
        ArgumentNullException.ThrowIfNull(properties);

        _turbine = turbine;
        _properties = properties;
    }

    /// <summary>
    /// Computes the current electrical power output in megawatts electric (MWe).
    /// </summary>
    /// <returns>The electrical power output in MWe.</returns>
    public double GenerateElectricityMw() => _turbine.MechanicalPowerMw * _properties.GeneratorEfficiencyRatio;
}