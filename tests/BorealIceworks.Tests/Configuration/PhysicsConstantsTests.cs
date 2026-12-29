using BorealIceworks.Core.Configuration;
using Xunit;

namespace BorealIceworks.Tests.Configuration;

public sealed class PhysicsConstantsTests
{
    [Fact]
    public void Defaults_AllConstants_ArePositiveAndFinite()
    {
        // Arrange
        double[] doubleConstants =
        [
            PhysicsConstants.FixedStepSeconds,
            PhysicsConstants.GameSecondsPerRealSecond,
            PhysicsConstants.ScramRecoveryTemperatureC,
            PhysicsConstants.StartupPowerThresholdMw,
            PhysicsConstants.ShutdownPowerThresholdMw,
            PhysicsConstants.OverheatClearTemperatureC,
            PhysicsConstants.FrozenThawTemperatureC,
            PhysicsConstants.MeltdownTemperatureC,
            PhysicsConstants.MeltdownDurationSeconds,
            PhysicsConstants.UraniumSpecificPowerMwPerKg,
            PhysicsConstants.UraniumWasteActivityBqPerKg,
            PhysicsConstants.UraniumWasteHalfLifeSeconds,
            PhysicsConstants.MoxSpecificPowerMwPerKg,
            PhysicsConstants.MoxWasteActivityBqPerKg,
            PhysicsConstants.MoxWasteHalfLifeSeconds,
            PhysicsConstants.ModeratorLightWaterEfficiency,
            PhysicsConstants.ModeratorHeavyWaterEfficiency,
            PhysicsConstants.ModeratorGraphiteEfficiency,
        ];

        // Act & Assert
        Assert.True(PhysicsConstants.MaxStepsPerUpdate > 0);
        Assert.All(doubleConstants, value =>
        {
            Assert.True(double.IsFinite(value));
            Assert.True(value > 0.0);
        });
    }

    [Fact]
    public void Defaults_StartupPowerThreshold_IsGreaterThanShutdownThreshold()
    {
        // Arrange
        const double startupThreshold = PhysicsConstants.StartupPowerThresholdMw;
        const double shutdownThreshold = PhysicsConstants.ShutdownPowerThresholdMw;

        // Act
        var isGreater = startupThreshold > shutdownThreshold;

        // Assert
        Assert.True(isGreater);
    }

    [Fact]
    public void Defaults_TemperatureThresholds_AreOrdered()
    {
        // Arrange
        const double scramRecovery = PhysicsConstants.ScramRecoveryTemperatureC;
        const double overheatClear = PhysicsConstants.OverheatClearTemperatureC;
        const double meltdown = PhysicsConstants.MeltdownTemperatureC;

        // Act
        var isOrdered = scramRecovery < overheatClear && overheatClear < meltdown;

        // Assert
        Assert.True(isOrdered);
    }
}