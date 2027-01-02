using System.Text.Json;
using System.Text.Json.Nodes;
using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Cooling;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Power;
using BorealIceworks.Core.Reactors;
using Xunit;

namespace BorealIceworks.Tests.Configuration;

public sealed class PhysicsConfigLoaderTests
{
    private const string ValidJson = """
        {
            "fixedStepSeconds": 0.5,
            "maxStepsPerUpdate": 30,
            "gameSecondsPerRealSecond": 120.0,
            "scramRecoveryTemperatureC": 90.0,
            "startupPowerThresholdMw": 8.0,
            "shutdownPowerThresholdMw": 2.5,
            "overheatClearTemperatureC": 320.0,
            "frozenThawTemperatureC": 3.0,
            "meltdownTemperatureC": 750.0,
            "meltdownDurationSeconds": 45.0,
            "uraniumFuel": {
                "specificPowerMwPerKg": 3.5,
                "wasteActivityBqPerKg": 1.2e13,
                "wasteHalfLifeSeconds": 9.0e8,
                "energyMjPerKg": 9.0e5,
                "xenonBuildupFactor": 1.1
            },
            "moxFuel": {
                "specificPowerMwPerKg": 4.5,
                "wasteActivityBqPerKg": 3.4e13,
                "wasteHalfLifeSeconds": 1.8e9,
                "energyMjPerKg": 1.2e6,
                "xenonBuildupFactor": 1.4
            },
            "moderator": {
                "lightWaterEfficiency": 0.98,
                "heavyWaterEfficiency": 0.92,
                "graphiteEfficiency": 0.85
            },
            "fuelRod": {
                "heatCapacityMjPerC": 6.5,
                "initialTemperatureC": 25.0,
                "minTemperatureC": -40.0,
                "maxTemperatureC": 2800.0
            },
            "reactorCore": {
                "iodineTauSeconds": 3000.0,
                "xenonTauSeconds": 4800.0,
                "xenonSourceRatio": 0.55,
                "xenonBurnoffBaseRatio": 0.25,
                "xenonMaxPowerPenalty": 0.65,
                "spentFuelRatio": 0.08
            },
            "controlRoom": {
                "overheatEntryTemperatureC": 390.0,
                "frozenEntryTemperatureC": -2.0
            },
            "cooling": {
                "primaryHeatTransferMwPerC": 3.5,
                "primaryHeatCapacityMjPerC": 550.0,
                "primaryInitialTemperatureC": 22.0,
                "steamGeneratorHeatTransferMwPerC": 3.2,
                "secondaryHeatCapacityMjPerC": 320.0,
                "secondaryInitialTemperatureC": 21.0,
                "secondaryAmbientLossMwPerC": 0.06,
                "secondaryFreezeTemperatureC": -1.0,
                "secondaryThawTemperatureC": 6.0,
                "steamMassFlowKgPerSecPerC": 0.35,
                "steamBoilingTemperatureC": 100.0,
                "antiFreezeHeaterPowerMw": 6.0,
                "antiFreezeHeaterPriority": 2,
                "eccsMaxCoolingPowerMw": 120.0,
                "eccsInitialWaterReserveKg": 60000.0,
                "eccsLatentHeatMjPerKg": 2.3,
                "minTemperatureC": -45.0,
                "maxTemperatureC": 950.0
            },
            "powerConversion": {
                "steamLatentHeatMjPerKg": 2.3,
                "condenserCoolingWaterTemperatureC": 4.0,
                "turbineEfficiencyRatio": 0.8,
                "turbineMaxRpm": 3600.0,
                "turbineRatedPowerMw": 75.0,
                "generatorEfficiencyRatio": 0.95
            },
            "powerGrid": {
                "propulsionMotorPriority": 4,
                "propulsionMotorDefaultDemandMw": 2.5,
                "radarPriority": 2,
                "radarBasePowerMw": 1.5,
                "radarActiveScanPowerMw": 5.0
            }
        }
        """;

    [Fact]
    public void Parse_ValidJson_ReturnsAllValues()
    {
        // Arrange
        const string json = ValidJson;
        var expectedUranium = new FuelProperties(3.5, 1.2e13, 9.0e8, 9.0e5, 1.1);
        var expectedMox = new FuelProperties(4.5, 3.4e13, 1.8e9, 1.2e6, 1.4);
        var expectedModerator = new ModeratorProperties(0.98, 0.92, 0.85);
        var expectedFuelRod = new FuelRodProperties(6.5, 25.0, -40.0, 2800.0);
        var expectedReactorCore = new ReactorCoreProperties(3000.0, 4800.0, 0.55, 0.25, 0.65, 0.08);
        var expectedControlRoom = new ControlRoomProperties(390.0, -2.0);
        var expectedCooling = new CoolingProperties(
            3.5, 550.0, 22.0, 3.2, 320.0, 21.0, 0.06, -1.0, 6.0, 0.35, 100.0, 6.0, 2, 120.0, 60000.0, 2.3, -45.0, 950.0);
        var expectedPowerConversion = new PowerConversionProperties(2.3, 4.0, 0.8, 3600.0, 75.0, 0.95);
        var expectedPowerGrid = new PowerGridProperties(4, 2.5, 2, 1.5, 5.0);

        // Act
        PhysicsConfig config = PhysicsConfigLoader.Parse(json);

        // Assert
        Assert.Equal(0.5, config.FixedStepSeconds);
        Assert.Equal(30, config.MaxStepsPerUpdate);
        Assert.Equal(120.0, config.GameSecondsPerRealSecond);
        Assert.Equal(90.0, config.ScramRecoveryTemperatureC);
        Assert.Equal(8.0, config.StartupPowerThresholdMw);
        Assert.Equal(2.5, config.ShutdownPowerThresholdMw);
        Assert.Equal(320.0, config.OverheatClearTemperatureC);
        Assert.Equal(3.0, config.FrozenThawTemperatureC);
        Assert.Equal(750.0, config.MeltdownTemperatureC);
        Assert.Equal(45.0, config.MeltdownDurationSeconds);
        Assert.Equal(expectedUranium, config.UraniumFuel);
        Assert.Equal(expectedMox, config.MoxFuel);
        Assert.Equal(expectedModerator, config.Moderator);
        Assert.Equal(expectedFuelRod, config.FuelRod);
        Assert.Equal(expectedReactorCore, config.ReactorCore);
        Assert.Equal(expectedControlRoom, config.ControlRoom);
        Assert.Equal(expectedCooling, config.Cooling);
        Assert.Equal(expectedPowerConversion, config.PowerConversion);
        Assert.Equal(expectedPowerGrid, config.PowerGrid);
    }

    [Theory]
    [InlineData("fixedStepSeconds")]
    [InlineData("maxStepsPerUpdate")]
    [InlineData("gameSecondsPerRealSecond")]
    [InlineData("scramRecoveryTemperatureC")]
    [InlineData("startupPowerThresholdMw")]
    [InlineData("shutdownPowerThresholdMw")]
    [InlineData("overheatClearTemperatureC")]
    [InlineData("frozenThawTemperatureC")]
    [InlineData("meltdownTemperatureC")]
    [InlineData("meltdownDurationSeconds")]
    [InlineData("uraniumFuel")]
    [InlineData("moxFuel")]
    [InlineData("moderator")]
    [InlineData("fuelRod")]
    [InlineData("reactorCore")]
    [InlineData("controlRoom")]
    [InlineData("cooling")]
    [InlineData("powerConversion")]
    [InlineData("powerGrid")]
    public void Parse_MissingField_ThrowsWithFieldName(string missingField)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        if (!root.Remove(missingField))
        {
            throw new InvalidOperationException($"Test setup failed: field '{missingField}' was not present.");
        }

        string json = root.ToJsonString();

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(missingField, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("uraniumFuel", "specificPowerMwPerKg")]
    [InlineData("uraniumFuel", "wasteActivityBqPerKg")]
    [InlineData("uraniumFuel", "wasteHalfLifeSeconds")]
    [InlineData("uraniumFuel", "energyMjPerKg")]
    [InlineData("uraniumFuel", "xenonBuildupFactor")]
    [InlineData("moxFuel", "specificPowerMwPerKg")]
    [InlineData("moxFuel", "wasteActivityBqPerKg")]
    [InlineData("moxFuel", "wasteHalfLifeSeconds")]
    [InlineData("moxFuel", "energyMjPerKg")]
    [InlineData("moxFuel", "xenonBuildupFactor")]
    public void Parse_MissingFuelField_ThrowsWithFieldPath(string fuelObjectName, string missingField)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        JsonObject fuelObject = root[fuelObjectName]!.AsObject();
        if (!fuelObject.Remove(missingField))
        {
            throw new InvalidOperationException($"Test setup failed: field '{fuelObjectName}.{missingField}' was not present.");
        }

        string json = root.ToJsonString();
        string expectedPath = $"{fuelObjectName}.{missingField}";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(expectedPath, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("frozenThawTemperatureC")]
    [InlineData("maxStepsPerUpdate")]
    [InlineData("uraniumFuel")]
    [InlineData("moxFuel")]
    [InlineData("moderator")]
    [InlineData("fuelRod")]
    [InlineData("reactorCore")]
    [InlineData("controlRoom")]
    [InlineData("cooling")]
    [InlineData("powerConversion")]
    [InlineData("powerGrid")]
    public void Parse_NullField_ThrowsConfigurationException(string nullField)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        root[nullField] = null;
        string json = root.ToJsonString();

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(nullField, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_MalformedJson_ThrowsConfigurationException()
    {
        // Arrange
        const string malformedJson = "{ \"fixedStepSeconds\": 1.0, ";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(malformedJson));

        // Assert
        Assert.IsAssignableFrom<JsonException>(exception.InnerException);
    }

    [Theory]
    [InlineData("fixedStepSeconds", "0.0")]
    [InlineData("fixedStepSeconds", "-1.0")]
    [InlineData("maxStepsPerUpdate", "0")]
    [InlineData("maxStepsPerUpdate", "-5")]
    [InlineData("gameSecondsPerRealSecond", "0.0")]
    [InlineData("gameSecondsPerRealSecond", "-60.0")]
    [InlineData("shutdownPowerThresholdMw", "-0.1")]
    [InlineData("meltdownDurationSeconds", "0.0")]
    [InlineData("meltdownDurationSeconds", "-10.0")]
    public void Parse_OutOfRangeValue_ThrowsConfigurationException(string fieldName, string rawJsonValue)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        root[fieldName] = JsonNode.Parse(rawJsonValue);
        string json = root.ToJsonString();

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Theory]
    [InlineData("uraniumFuel", "specificPowerMwPerKg", "0.0")]
    [InlineData("uraniumFuel", "energyMjPerKg", "0.0")]
    [InlineData("uraniumFuel", "xenonBuildupFactor", "-0.5")]
    [InlineData("moxFuel", "wasteActivityBqPerKg", "-1.0")]
    [InlineData("moxFuel", "wasteHalfLifeSeconds", "0.0")]
    [InlineData("moxFuel", "energyMjPerKg", "-1.0")]
    [InlineData("moxFuel", "xenonBuildupFactor", "0.0")]
    public void Parse_OutOfRangeFuelField_ThrowsWithFieldPath(
        string fuelObjectName,
        string fieldName,
        string rawJsonValue)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        root[fuelObjectName]!.AsObject()[fieldName] = JsonNode.Parse(rawJsonValue);
        string json = root.ToJsonString();
        string expectedPath = $"{fuelObjectName}.{fieldName}";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(expectedPath, exception.Message, StringComparison.Ordinal);
        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Theory]
    [InlineData("lightWaterEfficiency", null, false)]
    [InlineData("heavyWaterEfficiency", null, false)]
    [InlineData("graphiteEfficiency", null, false)]
    [InlineData("lightWaterEfficiency", "null", false)]
    [InlineData("heavyWaterEfficiency", "\"high\"", false)]
    [InlineData("lightWaterEfficiency", "0.0", true)]
    [InlineData("heavyWaterEfficiency", "-0.1", true)]
    [InlineData("graphiteEfficiency", "1.01", true)]
    public void Parse_InvalidModeratorField_ThrowsWithFieldPath(
        string fieldName,
        string? rawJsonValue,
        bool expectOutOfRangeInner)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        JsonObject moderatorObject = root["moderator"]!.AsObject();
        if (rawJsonValue is null)
        {
            if (!moderatorObject.Remove(fieldName))
            {
                throw new InvalidOperationException($"Test setup failed: field 'moderator.{fieldName}' was not present.");
            }
        }
        else
        {
            moderatorObject[fieldName] = JsonNode.Parse(rawJsonValue);
        }

        string json = root.ToJsonString();
        string expectedPath = $"moderator.{fieldName}";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(expectedPath, exception.Message, StringComparison.Ordinal);
        if (expectOutOfRangeInner)
        {
            Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
        }
    }

    [Theory]
    [InlineData("heatCapacityMjPerC", null, null)]
    [InlineData("initialTemperatureC", null, null)]
    [InlineData("minTemperatureC", null, null)]
    [InlineData("maxTemperatureC", null, null)]
    [InlineData("heatCapacityMjPerC", "null", null)]
    [InlineData("initialTemperatureC", "\"warm\"", null)]
    [InlineData("heatCapacityMjPerC", "0.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("heatCapacityMjPerC", "-5.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("minTemperatureC", "2800.0", typeof(ArgumentException))]
    [InlineData("minTemperatureC", "2900.0", typeof(ArgumentException))]
    [InlineData("initialTemperatureC", "-41.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("initialTemperatureC", "2801.0", typeof(ArgumentOutOfRangeException))]
    public void Parse_InvalidFuelRodField_ThrowsWithFieldPath(
        string fieldName,
        string? rawJsonValue,
        Type? expectedInnerType)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        JsonObject fuelRodObject = root["fuelRod"]!.AsObject();
        if (rawJsonValue is null)
        {
            if (!fuelRodObject.Remove(fieldName))
            {
                throw new InvalidOperationException($"Test setup failed: field 'fuelRod.{fieldName}' was not present.");
            }
        }
        else
        {
            fuelRodObject[fieldName] = JsonNode.Parse(rawJsonValue);
        }

        string json = root.ToJsonString();
        string expectedPath = $"fuelRod.{fieldName}";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(expectedPath, exception.Message, StringComparison.Ordinal);
        if (expectedInnerType is not null)
        {
            Assert.IsType(expectedInnerType, exception.InnerException);
        }
    }

    [Theory]
    [InlineData("iodineTauSeconds", null, false)]
    [InlineData("xenonTauSeconds", null, false)]
    [InlineData("xenonSourceRatio", null, false)]
    [InlineData("xenonBurnoffBaseRatio", null, false)]
    [InlineData("xenonMaxPowerPenalty", null, false)]
    [InlineData("spentFuelRatio", null, false)]
    [InlineData("iodineTauSeconds", "0.0", true)]
    [InlineData("xenonTauSeconds", "-10.0", true)]
    [InlineData("xenonSourceRatio", "1.1", true)]
    [InlineData("xenonBurnoffBaseRatio", "0.0", true)]
    [InlineData("xenonMaxPowerPenalty", "-0.1", true)]
    [InlineData("spentFuelRatio", "1.01", true)]
    public void Parse_InvalidReactorCoreField_ThrowsWithFieldPath(
        string fieldName,
        string? rawJsonValue,
        bool expectOutOfRangeInner)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        JsonObject reactorCoreObject = root["reactorCore"]!.AsObject();
        if (rawJsonValue is null)
        {
            if (!reactorCoreObject.Remove(fieldName))
            {
                throw new InvalidOperationException($"Test setup failed: field 'reactorCore.{fieldName}' was not present.");
            }
        }
        else
        {
            reactorCoreObject[fieldName] = JsonNode.Parse(rawJsonValue);
        }

        string json = root.ToJsonString();
        string expectedPath = $"reactorCore.{fieldName}";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(expectedPath, exception.Message, StringComparison.Ordinal);
        if (expectOutOfRangeInner)
        {
            Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
        }
    }

    [Theory]
    [InlineData("overheatEntryTemperatureC", null)]
    [InlineData("frozenEntryTemperatureC", null)]
    [InlineData("overheatEntryTemperatureC", "null")]
    [InlineData("frozenEntryTemperatureC", "\"cold\"")]
    public void Parse_InvalidControlRoomField_ThrowsWithFieldPath(string fieldName, string? rawJsonValue)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        JsonObject controlRoomObject = root["controlRoom"]!.AsObject();
        if (rawJsonValue is null)
        {
            if (!controlRoomObject.Remove(fieldName))
            {
                throw new InvalidOperationException($"Test setup failed: field 'controlRoom.{fieldName}' was not present.");
            }
        }
        else
        {
            controlRoomObject[fieldName] = JsonNode.Parse(rawJsonValue);
        }

        string json = root.ToJsonString();
        string expectedPath = $"controlRoom.{fieldName}";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(expectedPath, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("primaryHeatTransferMwPerC", null, null)]
    [InlineData("primaryHeatTransferMwPerC", "0.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("primaryHeatCapacityMjPerC", "-1.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("secondaryHeatCapacityMjPerC", "0.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("secondaryFreezeTemperatureC", "6.0", typeof(ArgumentException))]
    [InlineData("antiFreezeHeaterPriority", "-1", typeof(ArgumentOutOfRangeException))]
    [InlineData("eccsLatentHeatMjPerKg", "0.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("minTemperatureC", "950.0", typeof(ArgumentException))]
    public void Parse_InvalidCoolingField_ThrowsWithFieldPath(
        string fieldName,
        string? rawJsonValue,
        Type? expectedInnerType)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        JsonObject coolingObject = root["cooling"]!.AsObject();
        if (rawJsonValue is null)
        {
            if (!coolingObject.Remove(fieldName))
            {
                throw new InvalidOperationException($"Test setup failed: field 'cooling.{fieldName}' was not present.");
            }
        }
        else
        {
            coolingObject[fieldName] = JsonNode.Parse(rawJsonValue);
        }

        string json = root.ToJsonString();
        string expectedPath = $"cooling.{fieldName}";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(expectedPath, exception.Message, StringComparison.Ordinal);
        if (expectedInnerType is not null)
        {
            Assert.IsType(expectedInnerType, exception.InnerException);
        }
    }

    [Theory]
    [InlineData("steamLatentHeatMjPerKg", null, null)]
    [InlineData("condenserCoolingWaterTemperatureC", "null", null)]
    [InlineData("turbineMaxRpm", "\"fast\"", null)]
    [InlineData("steamLatentHeatMjPerKg", "0.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("condenserCoolingWaterTemperatureC", "-273.15", typeof(ArgumentOutOfRangeException))]
    [InlineData("turbineEfficiencyRatio", "0.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("turbineEfficiencyRatio", "1.01", typeof(ArgumentOutOfRangeException))]
    [InlineData("turbineMaxRpm", "-1.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("turbineRatedPowerMw", "0.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("generatorEfficiencyRatio", "0.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("generatorEfficiencyRatio", "1.01", typeof(ArgumentOutOfRangeException))]
    public void Parse_InvalidPowerConversionField_ThrowsWithFieldPath(
        string fieldName,
        string? rawJsonValue,
        Type? expectedInnerType)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        JsonObject powerConversionObject = root["powerConversion"]!.AsObject();
        if (rawJsonValue is null)
        {
            if (!powerConversionObject.Remove(fieldName))
            {
                throw new InvalidOperationException($"Test setup failed: field 'powerConversion.{fieldName}' was not present.");
            }
        }
        else
        {
            powerConversionObject[fieldName] = JsonNode.Parse(rawJsonValue);
        }

        string json = root.ToJsonString();
        string expectedPath = $"powerConversion.{fieldName}";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(expectedPath, exception.Message, StringComparison.Ordinal);
        if (expectedInnerType is not null)
        {
            Assert.IsType(expectedInnerType, exception.InnerException);
        }
    }

    [Theory]
    [InlineData("propulsionMotorPriority", null, null)]
    [InlineData("radarActiveScanPowerMw", "null", null)]
    [InlineData("propulsionMotorDefaultDemandMw", "\"high\"", null)]
    [InlineData("propulsionMotorPriority", "-1", typeof(ArgumentOutOfRangeException))]
    [InlineData("propulsionMotorDefaultDemandMw", "-0.1", typeof(ArgumentOutOfRangeException))]
    [InlineData("radarPriority", "-1", typeof(ArgumentOutOfRangeException))]
    [InlineData("radarBasePowerMw", "-1.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("radarActiveScanPowerMw", "-1.0", typeof(ArgumentOutOfRangeException))]
    [InlineData("radarActiveScanPowerMw", "1.0", typeof(ArgumentException))]
    public void Parse_InvalidPowerGridField_ThrowsWithFieldPath(
        string fieldName,
        string? rawJsonValue,
        Type? expectedInnerType)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        JsonObject powerGridObject = root["powerGrid"]!.AsObject();
        if (rawJsonValue is null)
        {
            if (!powerGridObject.Remove(fieldName))
            {
                throw new InvalidOperationException($"Test setup failed: field 'powerGrid.{fieldName}' was not present.");
            }
        }
        else
        {
            powerGridObject[fieldName] = JsonNode.Parse(rawJsonValue);
        }

        string json = root.ToJsonString();
        string expectedPath = $"powerGrid.{fieldName}";

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.Contains(expectedPath, exception.Message, StringComparison.Ordinal);
        if (expectedInnerType is not null)
        {
            Assert.IsType(expectedInnerType, exception.InnerException);
        }
    }

    [Theory]
    [InlineData(5.0, 5.0)]
    [InlineData(4.0, 5.0)]
    public void Parse_StartupNotAboveShutdown_ThrowsConfigurationException(double startupMw, double shutdownMw)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        root["startupPowerThresholdMw"] = startupMw;
        root["shutdownPowerThresholdMw"] = shutdownMw;
        string json = root.ToJsonString();

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.IsType<ArgumentException>(exception.InnerException);
    }

    [Theory]
    [InlineData(320.0, 320.0, 750.0)]
    [InlineData(360.0, 320.0, 750.0)]
    [InlineData(90.0, 750.0, 750.0)]
    [InlineData(90.0, 800.0, 750.0)]
    public void Parse_UnorderedTemperatures_ThrowsConfigurationException(
        double scramRecoveryC,
        double overheatClearC,
        double meltdownC)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        root["scramRecoveryTemperatureC"] = scramRecoveryC;
        root["overheatClearTemperatureC"] = overheatClearC;
        root["meltdownTemperatureC"] = meltdownC;
        string json = root.ToJsonString();

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.IsType<ArgumentException>(exception.InnerException);
    }

    [Theory]
    [InlineData(320.0, -2.0)]
    [InlineData(750.0, -2.0)]
    [InlineData(390.0, 3.0)]
    public void Parse_UnorderedControlRoomThresholds_ThrowsConfigurationException(
        double overheatEntryC,
        double frozenEntryC)
    {
        // Arrange
        JsonObject root = JsonNode.Parse(ValidJson)!.AsObject();
        JsonObject controlRoomObject = root["controlRoom"]!.AsObject();
        controlRoomObject["overheatEntryTemperatureC"] = overheatEntryC;
        controlRoomObject["frozenEntryTemperatureC"] = frozenEntryC;
        string json = root.ToJsonString();

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Parse(json));

        // Assert
        Assert.IsType<ArgumentException>(exception.InnerException);
        Assert.Contains("controlRoom", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_MissingFile_ThrowsConfigurationException()
    {
        // Arrange
        string missingPath = Path.Combine(Path.GetTempPath(), $"boreal-missing-{Guid.NewGuid():N}.json");

        // Act
        var exception = Assert.Throws<ConfigurationException>(() => PhysicsConfigLoader.Load(missingPath));

        // Assert
        Assert.IsType<FileNotFoundException>(exception.InnerException);
    }

    [Fact]
    public void Load_RepositoryPhysicsJson_EqualsDefault()
    {
        // Arrange
        string path = Path.Combine(AppContext.BaseDirectory, "data", "physics.json");

        // Act
        PhysicsConfig actual = PhysicsConfigLoader.Load(path);

        // Assert
        Assert.Equal(PhysicsConfig.Default, actual);
    }
}