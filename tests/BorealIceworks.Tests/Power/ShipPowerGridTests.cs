using BorealIceworks.Core.Configuration;
using BorealIceworks.Core.Cooling;
using BorealIceworks.Core.Power;
using Xunit;

namespace BorealIceworks.Tests.Power;

public sealed class ShipPowerGridTests
{
    public static TheoryData<double> InvalidPowerValues() =>
    [
        double.NaN,
        double.PositiveInfinity,
        double.NegativeInfinity,
        -0.01
    ];

    [Fact]
    public void DefaultConsumers_MatchConfiguredPrioritiesAndDemands()
    {
        // Arrange
        PhysicsConfig config = PhysicsConfig.Default;
        var heater = new AntiFreezeHeater("Anti-Freeze", config.Cooling);
        var motor = new PropulsionMotor("Propulsion", config.PowerGrid);
        var radar = new RadarSystem("Radar", config.PowerGrid);

        // Assert
        Assert.Equal(3, heater.Priority);
        Assert.Equal(2, motor.Priority);
        Assert.Equal(1, radar.Priority);
        Assert.Equal(0.0, motor.GetRequiredPowerMw());
        Assert.Equal(1.0, radar.GetRequiredPowerMw());

        radar.SetActiveScan(true);
        Assert.Equal(4.0, radar.GetRequiredPowerMw());
    }

    [Fact]
    public void NestedGroups_AggregateDemandAcrossHierarchyIncludingEmptyGroups()
    {
        // Arrange
        PhysicsConfig config = PhysicsConfig.Default;
        var heater = new AntiFreezeHeater("Anti-Freeze", config.Cooling);
        heater.SetEnabled(true);
        var motor = new PropulsionMotor("Main Motor", config.PowerGrid);
        motor.SetDemandMw(6.0);
        var radar = new RadarSystem("Radar", config.PowerGrid);
        radar.SetActiveScan(true);

        var emptyGroup = new PowerSubsystemGroup("Empty", priority: 50);
        var sensorsGroup = new PowerSubsystemGroup("Sensors", priority: 10);
        sensorsGroup.Add(radar);
        sensorsGroup.Add(emptyGroup);

        var root = new PowerSubsystemGroup("Ship Grid", priority: 0);
        root.Add(heater);
        root.Add(motor);
        root.Add(sensorsGroup);

        // Act
        double totalDemand = root.GetRequiredPowerMw();

        // Assert
        Assert.Equal(5.0 + 6.0 + 4.0, totalDemand, precision: 9);
        Assert.Equal(3, root.GetLeaves().Count());
    }

    [Fact]
    public void AllocatePower_ZeroSupply_CallsEveryLeafWithZeroAndClearsPreviousAllocations()
    {
        // Arrange
        var high = new SpyPowerConsumer("High", priority: 3, requiredMw: 5.0);
        var mid = new SpyPowerConsumer("Mid", priority: 2, requiredMw: 3.0);
        var low = new SpyPowerConsumer("Low", priority: 1, requiredMw: 2.0);
        var root = new PowerSubsystemGroup("Root");
        root.Add(high);
        root.Add(mid);
        root.Add(low);
        var grid = new ShipPowerGrid(root);

        grid.AllocatePower(20.0);
        high.ResetCallTracking();
        mid.ResetCallTracking();
        low.ResetCallTracking();

        // Act
        PowerDistribution distribution = grid.AllocatePower(0.0);

        // Assert
        Assert.Equal(1, high.CallCount);
        Assert.Equal(1, mid.CallCount);
        Assert.Equal(1, low.CallCount);
        Assert.Equal(0.0, high.LastAvailableMw);
        Assert.Equal(0.0, mid.LastAvailableMw);
        Assert.Equal(0.0, low.LastAvailableMw);
        Assert.All(distribution.Entries, entry => Assert.Equal(0.0, entry.AllocatedMw));
        Assert.Equal(0.0, high.AllocatedPowerMw);
        Assert.Equal(0.0, mid.AllocatedPowerMw);
        Assert.Equal(0.0, low.AllocatedPowerMw);
    }

    [Fact]
    public void AllocatePower_ShedsByLeafPriorityRegardlessOfGroupPriority()
    {
        // Arrange
        PhysicsConfig config = PhysicsConfig.Default;
        var radar = new RadarSystem("Radar", config.PowerGrid);
        radar.SetActiveScan(true);
        var motor = new PropulsionMotor("Propulsion", config.PowerGrid);
        motor.SetDemandMw(5.0);
        var heater = new AntiFreezeHeater("Anti-Freeze", config.Cooling);
        heater.SetEnabled(true);

        var highPriorityGroup = new PowerSubsystemGroup("Critical Wrapper", priority: 100);
        highPriorityGroup.Add(radar);

        var lowPriorityGroup = new PowerSubsystemGroup("Auxiliary Wrapper", priority: 0);
        lowPriorityGroup.Add(motor);
        lowPriorityGroup.Add(heater);

        var root = new PowerSubsystemGroup("Root", priority: 1);
        root.Add(highPriorityGroup);
        root.Add(lowPriorityGroup);
        var grid = new ShipPowerGrid(root);

        // Act (5 MW heater + 2 MW partial motor + 0 MW radar)
        PowerDistribution distribution = grid.AllocatePower(7.0);

        // Assert
        Assert.Equal(0.0, radar.AllocatedPowerMw, precision: 9);
        Assert.Equal(2.0, motor.AllocatedPowerMw, precision: 9);

        PowerDistributionEntry radarEntry = Assert.Single(distribution.Entries, e => e.Name == "Radar");
        PowerDistributionEntry motorEntry = Assert.Single(distribution.Entries, e => e.Name == "Propulsion");
        PowerDistributionEntry heaterEntry = Assert.Single(distribution.Entries, e => e.Name == "Anti-Freeze");

        Assert.Equal(0.0, radarEntry.AllocatedMw, precision: 9);
        Assert.Equal(2.0, motorEntry.AllocatedMw, precision: 9);
        Assert.Equal(5.0, heaterEntry.AllocatedMw, precision: 9);
        Assert.True(distribution.Entries.Sum(e => e.AllocatedMw) <= 7.0);
    }

    [Fact]
    public void AllocatePower_TieInLeafPriority_PreservesTreeOrder()
    {
        // Arrange
        var first = new SpyPowerConsumer("First", priority: 2, requiredMw: 4.0);
        var second = new SpyPowerConsumer("Second", priority: 2, requiredMw: 4.0);
        var third = new SpyPowerConsumer("Third", priority: 2, requiredMw: 4.0);
        var subGroup = new PowerSubsystemGroup("Sub");
        subGroup.Add(first);
        subGroup.Add(second);
        var root = new PowerSubsystemGroup("Root");
        root.Add(subGroup);
        root.Add(third);
        var grid = new ShipPowerGrid(root);

        // Act
        PowerDistribution distribution = grid.AllocatePower(6.0);

        // Assert
        Assert.Equal(4.0, first.AllocatedPowerMw, precision: 9);
        Assert.Equal(2.0, second.AllocatedPowerMw, precision: 9);
        Assert.Equal(0.0, third.AllocatedPowerMw, precision: 9);
        Assert.Equal(1, third.CallCount);
        Assert.Equal(["First", "Second", "Third"], distribution.Entries.Select(e => e.Name).ToArray());
    }

    [Fact]
    public void AllocatePower_SumOfAllocationsNeverExceedsAvailableSupply()
    {
        // Arrange
        var a = new SpyPowerConsumer("A", priority: 3, requiredMw: 0.1);
        var b = new SpyPowerConsumer("B", priority: 2, requiredMw: 0.2);
        var c = new SpyPowerConsumer("C", priority: 1, requiredMw: 0.4);
        var root = new PowerSubsystemGroup("Root");
        root.Add(a);
        root.Add(b);
        root.Add(c);
        var grid = new ShipPowerGrid(root);

        // Act
        PowerDistribution distribution = grid.AllocatePower(0.3);
        double totalAllocated = distribution.Entries.Sum(entry => entry.AllocatedMw);

        // Assert
        Assert.True(totalAllocated <= 0.3, $"Total allocated {totalAllocated} exceeded available supply 0.3.");
        Assert.Equal(0.3, totalAllocated, precision: 9);
        Assert.Equal(0.0, c.AllocatedPowerMw);
    }

    [Fact]
    public void PowerSubsystemGroup_AllocatePowerMw_UsesLeafPriorityAndCallsAllLeaves()
    {
        // Arrange
        var lowInHighGroup = new SpyPowerConsumer("LowInHighGroup", priority: 1, requiredMw: 3.0);
        var highInLowGroup = new SpyPowerConsumer("HighInLowGroup", priority: 3, requiredMw: 3.0);

        var highGroup = new PowerSubsystemGroup("HighGroup", priority: 100);
        highGroup.Add(lowInHighGroup);

        var lowGroup = new PowerSubsystemGroup("LowGroup", priority: 0);
        lowGroup.Add(highInLowGroup);

        var root = new PowerSubsystemGroup("Root");
        root.Add(highGroup);
        root.Add(lowGroup);

        // Act
        double allocated = root.AllocatePowerMw(3.0);

        // Assert
        Assert.Equal(3.0, allocated, precision: 9);
        Assert.Equal(3.0, highInLowGroup.AllocatedPowerMw, precision: 9);
        Assert.Equal(0.0, lowInHighGroup.AllocatedPowerMw, precision: 9);
        Assert.Equal(1, lowInHighGroup.CallCount);
    }

    [Fact]
    public void PowerSubsystemGroup_Add_RejectsNullSelfDuplicatesSharedLeavesAndCycles()
    {
        // Arrange
        var root = new PowerSubsystemGroup("Root");
        var mid = new PowerSubsystemGroup("Mid");
        var deep = new PowerSubsystemGroup("Deep");
        var motor = new PropulsionMotor("Motor", PhysicsConfig.Default.PowerGrid);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => root.Add(null!));
        Assert.Throws<ArgumentException>(() => root.Add(root));

        root.Add(mid);
        mid.Add(deep);
        deep.Add(motor);

        Assert.Throws<ArgumentException>(() => root.Add(mid));
        Assert.Throws<ArgumentException>(() => root.Add(motor));
        Assert.Throws<ArgumentException>(() => deep.Add(root));

        var separate = new PowerSubsystemGroup("Separate");
        separate.Add(motor);
        Assert.Throws<ArgumentException>(() => root.Add(separate));

        deep.Remove(motor);
        root.Add(motor);
        Assert.Single(root.GetLeaves());
    }

    [Fact]
    public void EmptyGroup_IsValidInGrid()
    {
        // Arrange
        var empty = new PowerSubsystemGroup("Empty");
        var grid = new ShipPowerGrid(empty);

        // Act
        double required = empty.GetRequiredPowerMw();
        double groupAllocated = empty.AllocatePowerMw(10.0);
        PowerDistribution distribution = grid.AllocatePower(10.0);

        // Assert
        Assert.Equal(0.0, required);
        Assert.Equal(0.0, groupAllocated);
        Assert.Empty(empty.GetLeaves());
        Assert.Empty(grid.GetConsumers());
        Assert.Empty(distribution.Entries);
    }

    [Fact]
    public void Collections_AreNotCastableToList()
    {
        // Arrange
        var motor = new PropulsionMotor("Motor", PhysicsConfig.Default.PowerGrid);
        var group = new PowerSubsystemGroup("Group");
        group.Add(motor);
        var grid = new ShipPowerGrid(group);
        PowerDistribution distribution = grid.AllocatePower(5.0);

        // Act
        IReadOnlyList<IPowerConsumer> children = group.GetChildren();
        IReadOnlyList<IPowerConsumer> consumers = grid.GetConsumers();
        IReadOnlyList<PowerDistributionEntry> entries = distribution.Entries;

        // Assert
        Assert.False(children is List<IPowerConsumer>);
        Assert.False(consumers is List<IPowerConsumer>);
        Assert.False(entries is List<PowerDistributionEntry>);
    }

    [Fact]
    public void LeafDemandReduction_ClampsPreviouslyAllocatedPower()
    {
        // Arrange
        var motor = new PropulsionMotor("Motor", PhysicsConfig.Default.PowerGrid);
        motor.SetDemandMw(8.0);
        motor.AllocatePowerMw(8.0);

        var radar = new RadarSystem("Radar", PhysicsConfig.Default.PowerGrid);
        radar.SetActiveScan(true);
        radar.AllocatePowerMw(4.0);

        // Act
        motor.SetDemandMw(0.0);
        radar.SetActiveScan(false);

        // Assert
        Assert.Equal(0.0, motor.AllocatedPowerMw);
        Assert.Equal(1.0, radar.AllocatedPowerMw);
    }

    [Theory]
    [MemberData(nameof(InvalidPowerValues))]
    public void PowerMethods_NonFiniteOrNegative_ThrowArgumentOutOfRangeException(double invalidMw)
    {
        // Arrange
        PowerGridProperties properties = PhysicsConfig.Default.PowerGrid;
        var motor = new PropulsionMotor("Motor", properties);
        var radar = new RadarSystem("Radar", properties);
        var group = new PowerSubsystemGroup("Group");
        group.Add(motor);
        var grid = new ShipPowerGrid(group);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => motor.SetDemandMw(invalidMw));
        Assert.Throws<ArgumentOutOfRangeException>(() => motor.AllocatePowerMw(invalidMw));
        Assert.Throws<ArgumentOutOfRangeException>(() => radar.AllocatePowerMw(invalidMw));
        Assert.Throws<ArgumentOutOfRangeException>(() => group.AllocatePowerMw(invalidMw));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.AllocatePower(invalidMw));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PowerDistributionEntry("Entry", invalidMw, 0.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PowerDistributionEntry("Entry", 0.0, invalidMw));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PowerGridProperties(2, invalidMw, 1, 1.0, 4.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PowerGridProperties(2, 0.0, 1, invalidMw, 4.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PowerGridProperties(2, 0.0, 1, 1.0, invalidMw));
    }

    private sealed class SpyPowerConsumer : IPowerConsumer
    {
        private readonly double _requiredMw;

        public SpyPowerConsumer(string name, int priority, double requiredMw)
        {
            Name = name;
            Priority = priority;
            _requiredMw = requiredMw;
        }

        public string Name { get; }
        public int Priority { get; }
        public double AllocatedPowerMw { get; private set; }
        public int CallCount { get; private set; }
        public double LastAvailableMw { get; private set; }

        public void ResetCallTracking()
        {
            CallCount = 0;
            LastAvailableMw = 0.0;
        }

        public double GetRequiredPowerMw() => _requiredMw;

        public double AllocatePowerMw(double availableMw)
        {
            CallCount++;
            LastAvailableMw = availableMw;
            double allocated = Math.Min(_requiredMw, availableMw);
            AllocatedPowerMw = allocated;
            return allocated;
        }

        public IEnumerable<IPowerConsumer> GetLeaves()
        {
            yield return this;
        }
    }
}