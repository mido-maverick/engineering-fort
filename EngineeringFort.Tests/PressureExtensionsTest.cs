namespace EngineeringFort.Tests;

public class PressureExtensionsTest
{
    static readonly Pressure Pressure = Pressure.FromKilopascals(2);
    static readonly Length Width = Length.FromCentimeters(30);

    [Fact]
    public void Multiply_PressureByWidth_ShouldBeTheLineLoad()
    {
        // Act
        var load = Pressure * Width;

        // Assert
        Assert.Equal(2_000 * 0.3, load.NewtonsPerMeter, 9);
    }

    [Fact]
    public void Multiply_WidthByPressure_ShouldBeTheLineLoad()
    {
        // Act
        var load = Width * Pressure;

        // Assert
        Assert.Equal(2_000 * 0.3, load.NewtonsPerMeter, 9);
    }
}
