namespace BorealIceworks.Core.Sensors;

/// <summary>
/// Observer receiving notifications from a <see cref="Sensor"/> publisher (D4).
/// </summary>
public interface ISensorObserver
{
    /// <summary>
    /// Handles a notification from the specified sensor.
    /// </summary>
    /// <param name="sensor">The publisher sensor.</param>
    void Update(Sensor sensor); 
}