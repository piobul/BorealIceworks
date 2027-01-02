using BorealIceworks.Core.Reactors;

namespace BorealIceworks.Core.Cooling;

/// <summary>
/// Represents a cooling subsystem capable of extracting thermal power from the reactor core context (D26).
/// </summary>
public interface ICoolingSystem
{
    /// <summary>
    /// Computes and extracts up to <paramref name="amountMw"/> megawatts of heat for the given fixed step
    /// without mutating <paramref name="core"/> temperatures directly (states apply cooling via <c>ReactorContext.HeatRemovedMw</c>).
    /// </summary>
    /// <param name="core">The reactor core whose current temperature is sampled.</param>
    /// <param name="amountMw">The requested heat removal rate in megawatts.</param>
    /// <param name="fixedDtSeconds">The fixed simulation step duration in simulation seconds.</param>
    /// <returns>The actual thermal power removed in megawatts.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="core"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="amountMw"/> is non-finite or negative, or when <paramref name="fixedDtSeconds"/> is non-finite.
    /// </exception>
    double RemoveHeat(ReactorCore core, double amountMw, double fixedDtSeconds);
}