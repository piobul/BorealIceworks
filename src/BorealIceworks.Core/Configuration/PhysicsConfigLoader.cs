using System.Text.Json;
using BorealIceworks.Core.Cooling;
using BorealIceworks.Core.Fuels;
using BorealIceworks.Core.Power;
using BorealIceworks.Core.Reactors;

namespace BorealIceworks.Core.Configuration;

/// <summary>
/// Parses and loads <see cref="PhysicsConfig"/> instances from camelCase JSON using <see cref="System.Text.Json"/> (D7, D21, D22, D25, D26, D27, D28).
/// </summary>
public static class PhysicsConfigLoader
{
    /// <summary>
    /// Parses and validates a <see cref="PhysicsConfig"/> from a camelCase JSON string.
    /// </summary>
    /// <param name="json">The JSON content representing all required physics configuration fields.</param>
    /// <returns>A validated <see cref="PhysicsConfig"/> instance.</returns>
    /// <exception cref="ConfigurationException">
    /// Thrown when <paramref name="json"/> is <see langword="null"/>, malformed, missing any required field,
    /// contains a <see langword="null"/> or wrongly typed field, or violates <see cref="PhysicsConfig"/> invariants.
    /// </exception>
    public static PhysicsConfig Parse(string json)
    {
        if (json is null)
        {
            throw new ConfigurationException("Physics configuration JSON must not be null.");
        }

        using JsonDocument document = ParseJsonDocument(json);
        JsonElement root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new ConfigurationException("Physics configuration JSON root must be an object.");
        }

        double fixedStepSeconds = GetRequiredDouble(root, "fixedStepSeconds");
        int maxStepsPerUpdate = GetRequiredInt32(root, "maxStepsPerUpdate");
        double gameSecondsPerRealSecond = GetRequiredDouble(root, "gameSecondsPerRealSecond");
        double scramRecoveryTemperatureC = GetRequiredDouble(root, "scramRecoveryTemperatureC");
        double startupPowerThresholdMw = GetRequiredDouble(root, "startupPowerThresholdMw");
        double shutdownPowerThresholdMw = GetRequiredDouble(root, "shutdownPowerThresholdMw");
        double overheatClearTemperatureC = GetRequiredDouble(root, "overheatClearTemperatureC");
        double frozenThawTemperatureC = GetRequiredDouble(root, "frozenThawTemperatureC");
        double meltdownTemperatureC = GetRequiredDouble(root, "meltdownTemperatureC");
        double meltdownDurationSeconds = GetRequiredDouble(root, "meltdownDurationSeconds");
        FuelProperties uraniumFuel = GetRequiredFuelProperties(root, "uraniumFuel");
        FuelProperties moxFuel = GetRequiredFuelProperties(root, "moxFuel");
        ModeratorProperties moderator = GetRequiredModeratorProperties(root, "moderator");
        FuelRodProperties fuelRod = GetRequiredFuelRodProperties(root, "fuelRod");
        ReactorCoreProperties reactorCore = GetRequiredReactorCoreProperties(root, "reactorCore");
        ControlRoomProperties controlRoom = GetRequiredControlRoomProperties(root, "controlRoom");
        CoolingProperties cooling = GetRequiredCoolingProperties(root, "cooling");
        PowerConversionProperties powerConversion = GetRequiredPowerConversionProperties(root, "powerConversion");
        PowerGridProperties powerGrid = GetRequiredPowerGridProperties(root, "powerGrid");

        try
        {
            return new PhysicsConfig(
                fixedStepSeconds,
                maxStepsPerUpdate,
                gameSecondsPerRealSecond,
                scramRecoveryTemperatureC,
                startupPowerThresholdMw,
                shutdownPowerThresholdMw,
                overheatClearTemperatureC,
                frozenThawTemperatureC,
                meltdownTemperatureC,
                meltdownDurationSeconds,
                uraniumFuel,
                moxFuel,
                moderator,
                fuelRod,
                reactorCore,
                controlRoom,
                cooling,
                powerConversion,
                powerGrid);
        }
        catch (ArgumentException ex)
        {
            throw new ConfigurationException($"Invalid physics configuration: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Reads, parses, and validates a <see cref="PhysicsConfig"/> from a JSON file on disk.
    /// </summary>
    /// <param name="filePath">The path to the physics configuration JSON file.</param>
    /// <returns>A validated <see cref="PhysicsConfig"/> instance.</returns>
    /// <exception cref="ConfigurationException">
    /// Thrown when <paramref name="filePath"/> is invalid, the file cannot be read,
    /// or its content fails parsing or validation.
    /// </exception>
    public static PhysicsConfig Load(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ConfigurationException("Physics configuration file path must not be null or whitespace.");
        }

        string json;
        try
        {
            json = File.ReadAllText(filePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            throw new ConfigurationException(
                $"Failed to read physics configuration file '{filePath}': {ex.Message}",
                ex);
        }

        return Parse(json);
    }

    private static JsonDocument ParseJsonDocument(string json)
    {
        try
        {
            return JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new ConfigurationException($"Failed to parse physics configuration JSON: {ex.Message}", ex);
        }
    }

    private static FuelProperties GetRequiredFuelProperties(JsonElement root, string objectName)
    {
        JsonElement element = GetRequiredObject(root, objectName);

        double specificPowerMwPerKg = GetRequiredDouble(element, "specificPowerMwPerKg", objectName);
        double wasteActivityBqPerKg = GetRequiredDouble(element, "wasteActivityBqPerKg", objectName);
        double wasteHalfLifeSeconds = GetRequiredDouble(element, "wasteHalfLifeSeconds", objectName);
        double energyMjPerKg = GetRequiredDouble(element, "energyMjPerKg", objectName);
        double xenonBuildupFactor = GetRequiredDouble(element, "xenonBuildupFactor", objectName);

        try
        {
            return new FuelProperties(
                specificPowerMwPerKg,
                wasteActivityBqPerKg,
                wasteHalfLifeSeconds,
                energyMjPerKg,
                xenonBuildupFactor);
        }
        catch (ArgumentException ex)
        {
            string fieldPath = string.IsNullOrEmpty(ex.ParamName) ? objectName : $"{objectName}.{ex.ParamName}";
            throw new ConfigurationException($"Invalid physics configuration field '{fieldPath}': {ex.Message}", ex);
        }
    }

    private static ModeratorProperties GetRequiredModeratorProperties(JsonElement root, string objectName)
    {
        JsonElement element = GetRequiredObject(root, objectName);

        double lightWaterEfficiency = GetRequiredDouble(element, "lightWaterEfficiency", objectName);
        double heavyWaterEfficiency = GetRequiredDouble(element, "heavyWaterEfficiency", objectName);
        double graphiteEfficiency = GetRequiredDouble(element, "graphiteEfficiency", objectName);

        try
        {
            return new ModeratorProperties(
                lightWaterEfficiency,
                heavyWaterEfficiency,
                graphiteEfficiency);
        }
        catch (ArgumentException ex)
        {
            string fieldPath = string.IsNullOrEmpty(ex.ParamName) ? objectName : $"{objectName}.{ex.ParamName}";
            throw new ConfigurationException($"Invalid physics configuration field '{fieldPath}': {ex.Message}", ex);
        }
    }

    private static FuelRodProperties GetRequiredFuelRodProperties(JsonElement root, string objectName)
    {
        JsonElement element = GetRequiredObject(root, objectName);

        double heatCapacityMjPerC = GetRequiredDouble(element, "heatCapacityMjPerC", objectName);
        double initialTemperatureC = GetRequiredDouble(element, "initialTemperatureC", objectName);
        double minTemperatureC = GetRequiredDouble(element, "minTemperatureC", objectName);
        double maxTemperatureC = GetRequiredDouble(element, "maxTemperatureC", objectName);

        try
        {
            return new FuelRodProperties(
                heatCapacityMjPerC,
                initialTemperatureC,
                minTemperatureC,
                maxTemperatureC);
        }
        catch (ArgumentException ex)
        {
            string fieldPath = string.IsNullOrEmpty(ex.ParamName) ? objectName : $"{objectName}.{ex.ParamName}";
            throw new ConfigurationException($"Invalid physics configuration field '{fieldPath}': {ex.Message}", ex);
        }
    }

    private static ReactorCoreProperties GetRequiredReactorCoreProperties(JsonElement root, string objectName)
    {
        JsonElement element = GetRequiredObject(root, objectName);

        double iodineTauSeconds = GetRequiredDouble(element, "iodineTauSeconds", objectName);
        double xenonTauSeconds = GetRequiredDouble(element, "xenonTauSeconds", objectName);
        double xenonSourceRatio = GetRequiredDouble(element, "xenonSourceRatio", objectName);
        double xenonBurnoffBaseRatio = GetRequiredDouble(element, "xenonBurnoffBaseRatio", objectName);
        double xenonMaxPowerPenalty = GetRequiredDouble(element, "xenonMaxPowerPenalty", objectName);
        double spentFuelRatio = GetRequiredDouble(element, "spentFuelRatio", objectName);

        try
        {
            return new ReactorCoreProperties(
                iodineTauSeconds,
                xenonTauSeconds,
                xenonSourceRatio,
                xenonBurnoffBaseRatio,
                xenonMaxPowerPenalty,
                spentFuelRatio);
        }
        catch (ArgumentException ex)
        {
            string fieldPath = string.IsNullOrEmpty(ex.ParamName) ? objectName : $"{objectName}.{ex.ParamName}";
            throw new ConfigurationException($"Invalid physics configuration field '{fieldPath}': {ex.Message}", ex);
        }
    }

    private static ControlRoomProperties GetRequiredControlRoomProperties(JsonElement root, string objectName)
    {
        JsonElement element = GetRequiredObject(root, objectName);

        double overheatEntryTemperatureC = GetRequiredDouble(element, "overheatEntryTemperatureC", objectName);
        double frozenEntryTemperatureC = GetRequiredDouble(element, "frozenEntryTemperatureC", objectName);

        try
        {
            return new ControlRoomProperties(
                overheatEntryTemperatureC,
                frozenEntryTemperatureC);
        }
        catch (ArgumentException ex)
        {
            string fieldPath = string.IsNullOrEmpty(ex.ParamName) ? objectName : $"{objectName}.{ex.ParamName}";
            throw new ConfigurationException($"Invalid physics configuration field '{fieldPath}': {ex.Message}", ex);
        }
    }

    private static CoolingProperties GetRequiredCoolingProperties(JsonElement root, string objectName)
    {
        JsonElement element = GetRequiredObject(root, objectName);

        double primaryHeatTransferMwPerC = GetRequiredDouble(element, "primaryHeatTransferMwPerC", objectName);
        double primaryHeatCapacityMjPerC = GetRequiredDouble(element, "primaryHeatCapacityMjPerC", objectName);
        double primaryInitialTemperatureC = GetRequiredDouble(element, "primaryInitialTemperatureC", objectName);
        double steamGeneratorHeatTransferMwPerC = GetRequiredDouble(element, "steamGeneratorHeatTransferMwPerC", objectName);
        double secondaryHeatCapacityMjPerC = GetRequiredDouble(element, "secondaryHeatCapacityMjPerC", objectName);
        double secondaryInitialTemperatureC = GetRequiredDouble(element, "secondaryInitialTemperatureC", objectName);
        double secondaryAmbientLossMwPerC = GetRequiredDouble(element, "secondaryAmbientLossMwPerC", objectName);
        double secondaryFreezeTemperatureC = GetRequiredDouble(element, "secondaryFreezeTemperatureC", objectName);
        double secondaryThawTemperatureC = GetRequiredDouble(element, "secondaryThawTemperatureC", objectName);
        double steamMassFlowKgPerSecPerC = GetRequiredDouble(element, "steamMassFlowKgPerSecPerC", objectName);
        double steamBoilingTemperatureC = GetRequiredDouble(element, "steamBoilingTemperatureC", objectName);
        double antiFreezeHeaterPowerMw = GetRequiredDouble(element, "antiFreezeHeaterPowerMw", objectName);
        int antiFreezeHeaterPriority = GetRequiredInt32(element, "antiFreezeHeaterPriority", objectName);
        double eccsMaxCoolingPowerMw = GetRequiredDouble(element, "eccsMaxCoolingPowerMw", objectName);
        double eccsInitialWaterReserveKg = GetRequiredDouble(element, "eccsInitialWaterReserveKg", objectName);
        double eccsLatentHeatMjPerKg = GetRequiredDouble(element, "eccsLatentHeatMjPerKg", objectName);
        double minTemperatureC = GetRequiredDouble(element, "minTemperatureC", objectName);
        double maxTemperatureC = GetRequiredDouble(element, "maxTemperatureC", objectName);

        try
        {
            return new CoolingProperties(
                primaryHeatTransferMwPerC,
                primaryHeatCapacityMjPerC,
                primaryInitialTemperatureC,
                steamGeneratorHeatTransferMwPerC,
                secondaryHeatCapacityMjPerC,
                secondaryInitialTemperatureC,
                secondaryAmbientLossMwPerC,
                secondaryFreezeTemperatureC,
                secondaryThawTemperatureC,
                steamMassFlowKgPerSecPerC,
                steamBoilingTemperatureC,
                antiFreezeHeaterPowerMw,
                antiFreezeHeaterPriority,
                eccsMaxCoolingPowerMw,
                eccsInitialWaterReserveKg,
                eccsLatentHeatMjPerKg,
                minTemperatureC,
                maxTemperatureC);
        }
        catch (ArgumentException ex)
        {
            string fieldPath = string.IsNullOrEmpty(ex.ParamName) ? objectName : $"{objectName}.{ex.ParamName}";
            throw new ConfigurationException($"Invalid physics configuration field '{fieldPath}': {ex.Message}", ex);
        }
    }

    private static PowerConversionProperties GetRequiredPowerConversionProperties(JsonElement root, string objectName)
    {
        JsonElement element = GetRequiredObject(root, objectName);

        double steamLatentHeatMjPerKg = GetRequiredDouble(element, "steamLatentHeatMjPerKg", objectName);
        double condenserCoolingWaterTemperatureC = GetRequiredDouble(element, "condenserCoolingWaterTemperatureC", objectName);
        double turbineEfficiencyRatio = GetRequiredDouble(element, "turbineEfficiencyRatio", objectName);
        double turbineMaxRpm = GetRequiredDouble(element, "turbineMaxRpm", objectName);
        double turbineRatedPowerMw = GetRequiredDouble(element, "turbineRatedPowerMw", objectName);
        double generatorEfficiencyRatio = GetRequiredDouble(element, "generatorEfficiencyRatio", objectName);

        try
        {
            return new PowerConversionProperties(
                steamLatentHeatMjPerKg,
                condenserCoolingWaterTemperatureC,
                turbineEfficiencyRatio,
                turbineMaxRpm,
                turbineRatedPowerMw,
                generatorEfficiencyRatio);
        }
        catch (ArgumentException ex)
        {
            string fieldPath = string.IsNullOrEmpty(ex.ParamName) ? objectName : $"{objectName}.{ex.ParamName}";
            throw new ConfigurationException($"Invalid physics configuration field '{fieldPath}': {ex.Message}", ex);
        }
    }

    private static PowerGridProperties GetRequiredPowerGridProperties(JsonElement root, string objectName)
    {
        JsonElement element = GetRequiredObject(root, objectName);

        int propulsionMotorPriority = GetRequiredInt32(element, "propulsionMotorPriority", objectName);
        double propulsionMotorDefaultDemandMw = GetRequiredDouble(element, "propulsionMotorDefaultDemandMw", objectName);
        int radarPriority = GetRequiredInt32(element, "radarPriority", objectName);
        double radarBasePowerMw = GetRequiredDouble(element, "radarBasePowerMw", objectName);
        double radarActiveScanPowerMw = GetRequiredDouble(element, "radarActiveScanPowerMw", objectName);

        try
        {
            return new PowerGridProperties(
                propulsionMotorPriority,
                propulsionMotorDefaultDemandMw,
                radarPriority,
                radarBasePowerMw,
                radarActiveScanPowerMw);
        }
        catch (ArgumentException ex)
        {
            string fieldPath = string.IsNullOrEmpty(ex.ParamName) ? objectName : $"{objectName}.{ex.ParamName}";
            throw new ConfigurationException($"Invalid physics configuration field '{fieldPath}': {ex.Message}", ex);
        }
    }

    private static JsonElement GetRequiredObject(JsonElement root, string objectName)
    {
        if (!root.TryGetProperty(objectName, out JsonElement element))
        {
            throw new ConfigurationException($"Missing required configuration field '{objectName}'.");
        }

        if (element.ValueKind == JsonValueKind.Null)
        {
            throw new ConfigurationException($"Configuration field '{objectName}' must not be null.");
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new ConfigurationException($"Configuration field '{objectName}' must be an object.");
        }

        return element;
    }

    private static double GetRequiredDouble(JsonElement parent, string propertyName, string? prefix = null)
    {
        string fieldPath = prefix is null ? propertyName : $"{prefix}.{propertyName}";

        if (!parent.TryGetProperty(propertyName, out JsonElement element))
        {
            throw new ConfigurationException($"Missing required configuration field '{fieldPath}'.");
        }

        if (element.ValueKind == JsonValueKind.Null)
        {
            throw new ConfigurationException($"Configuration field '{fieldPath}' must not be null.");
        }

        if (element.ValueKind != JsonValueKind.Number || !element.TryGetDouble(out double value))
        {
            throw new ConfigurationException($"Configuration field '{fieldPath}' must be a valid number.");
        }

        return value;
    }

    private static int GetRequiredInt32(JsonElement parent, string propertyName, string? prefix = null)
    {
        string fieldPath = prefix is null ? propertyName : $"{prefix}.{propertyName}";

        if (!parent.TryGetProperty(propertyName, out JsonElement element))
        {
            throw new ConfigurationException($"Missing required configuration field '{fieldPath}'.");
        }

        if (element.ValueKind == JsonValueKind.Null)
        {
            throw new ConfigurationException($"Configuration field '{fieldPath}' must not be null.");
        }

        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out int value))
        {
            throw new ConfigurationException($"Configuration field '{fieldPath}' must be a valid 32-bit integer.");
        }

        return value;
    }
}