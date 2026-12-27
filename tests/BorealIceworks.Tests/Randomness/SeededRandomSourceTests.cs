using BorealIceworks.Core.Randomness;
using Xunit;

namespace BorealIceworks.Tests.Randomness;

public sealed class SeededRandomSourceTests
{
    [Fact]
    public void NextDouble_SameSeed_ProducesIdenticalSequence()
    {
        // Arrange
        const int seed = 42;
        const int drawCount = 10;
        var first = new SeededRandomSource(seed);
        var second = new SeededRandomSource(seed);
        var firstSequence = new double[drawCount];
        var secondSequence = new double[drawCount];

        // Act
        for (int i = 0; i < drawCount; i++)
        {
            firstSequence[i] = first.NextDouble();
            secondSequence[i] = second.NextDouble();
        }

        // Assert
        Assert.Equal(firstSequence, secondSequence);
    }

    [Fact]
    public void NextDouble_DifferentSeeds_ProduceDifferentSequences()
    {
        // Arrange
        const int drawCount = 10;
        var first = new SeededRandomSource(1);
        var second = new SeededRandomSource(2);
        var firstSequence = new double[drawCount];
        var secondSequence = new double[drawCount];

        // Act
        for (int i = 0; i < drawCount; i++)
        {
            firstSequence[i] = first.NextDouble();
            secondSequence[i] = second.NextDouble();
        }

        // Assert
        Assert.NotEqual(firstSequence, secondSequence);
    }

    [Fact]
    public void NextDouble_ManyDraws_StaysInUnitRange()
    {
        // Arrange
        const int drawCount = 10_000;
        var source = new SeededRandomSource(12345);
        var values = new double[drawCount];

        // Act
        for (int i = 0; i < drawCount; i++)
        {
            values[i] = source.NextDouble();
        }

        // Assert
        Assert.All(values, value => Assert.True(value >= 0.0 && value < 1.0));
    }

    [Fact]
    public void DrawCount_NewInstance_IsZero()
    {
        // Arrange
        const int seed = 42;

        // Act
        var source = new SeededRandomSource(seed);

        // Assert
        Assert.Equal(0L, source.DrawCount);
    }

    [Fact]
    public void DrawCount_AfterEachDraw_IncrementsByOne()
    {
        // Arrange
        const int draws = 5;
        var source = new SeededRandomSource(42);
        var counts = new long[draws];
        var expected = new long[] { 1, 2, 3, 4, 5 };

        // Act
        for (int i = 0; i < draws; i++)
        {
            _ = source.NextDouble();
            counts[i] = source.DrawCount;
        }

        // Assert
        Assert.Equal(expected, counts);
    }

    [Fact]
    public void Constructor_WithDrawCount_ReproducesSubsequentValues()
    {
        // Arrange
        const int seed = 99;
        const long initialDraws = 7;
        const int subsequentDraws = 10;

        var baseline = new SeededRandomSource(seed);
        for (long i = 0; i < initialDraws; i++)
        {
            _ = baseline.NextDouble();
        }

        var expected = new double[subsequentDraws];
        for (int i = 0; i < subsequentDraws; i++)
        {
            expected[i] = baseline.NextDouble();
        }

        // Act
        var restored = new SeededRandomSource(seed, initialDraws);
        long drawCountAfterConstruction = restored.DrawCount;
        var actual = new double[subsequentDraws];
        for (int i = 0; i < subsequentDraws; i++)
        {
            actual[i] = restored.NextDouble();
        }

        // Assert
        Assert.Equal(initialDraws, drawCountAfterConstruction);
        Assert.Equal(expected, actual);
        Assert.Equal(initialDraws + subsequentDraws, restored.DrawCount);
    }

    [Fact]
    public void Constructor_WithZeroDrawCount_MatchesFreshInstance()
    {
        // Arrange
        const int seed = 77;
        const int drawCount = 10;
        var fresh = new SeededRandomSource(seed);
        var expected = new double[drawCount];
        for (int i = 0; i < drawCount; i++)
        {
            expected[i] = fresh.NextDouble();
        }

        // Act
        var withZero = new SeededRandomSource(seed, 0);
        long drawCountAfterConstruction = withZero.DrawCount;
        var actual = new double[drawCount];
        for (int i = 0; i < drawCount; i++)
        {
            actual[i] = withZero.NextDouble();
        }

        // Assert
        Assert.Equal(0L, drawCountAfterConstruction);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Constructor_NegativeDrawCount_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        const int seed = 42;
        const long negativeDrawCount = -1;

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new SeededRandomSource(seed, negativeDrawCount));

        // Assert
        Assert.Equal("drawCount", exception.ParamName);
    }
}