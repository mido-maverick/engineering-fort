namespace EngineeringFort.Tests;

public class BeamCheckTest
{
    [Fact]
    public void BeamCheck_ShouldBeCorrect()
    {
        // Arrange
        var beamCheck = new BeamCheck()
        {

        };

        // Act
        var result = beamCheck.IsValid;

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData("H150×75×5×7", 15 * 0.5)]                       // H·tw, not the 17.85 gross area
    [InlineData("C100×50×5×7.5", 10 * 0.5)]                     // H·tw, not the 11.92 gross area
    [InlineData("□100×100×3.2", 2 * (10 - 2 * 0.32) * 0.32)]    // both webs, clear height
    [InlineData("□100×100×2.0", 2 * (10 - 2 * 0.2) * 0.2)]
    [InlineData("□75×125×2.0", 2 * (12.5 - 2 * 0.2) * 0.2)]     // the 125 mm depth
    public void BeamCheck_MaximumShearStress_ShouldAverageOverTheWebOfASteelShape(string name, double shearArea)
    {
        // Arrange — a simple span, so V = wL/2 = 10 × 300 / 2 = 1500 kgf
        var beamCheck = new BeamCheck()
        {
            UniformlyDistributedLoad = ForcePerLength.FromKilogramsForcePerCentimeter(10),
            BeamForm = SteelConstructionManual.BeamForm.Simple,
            Length = Length.FromCentimeters(300),
            CrossSection = SteelConstructionManual.SteelSpecs.Presets[name].CrossSection,
        };

        // Act
        var result = beamCheck.MaximumShearStress;

        // Assert
        Assert.Equal(1500 / shearArea, result.KilogramsForcePerSquareCentimeter, 5);
    }

    [Fact]
    public void BeamCheck_ShearShapeFactorOfOne_ShouldAverageOverTheWholeOfASolidSection()
    {
        // Arrange — a 4.5 × 9 timber, its shape factor set aside
        var beamCheck = new BeamCheck()
        {
            UniformlyDistributedLoad = ForcePerLength.FromKilogramsForcePerCentimeter(10),
            BeamForm = SteelConstructionManual.BeamForm.Simple,
            Length = Length.FromCentimeters(300),
            CrossSection = new RectangularCrossSection
            {
                Width = Length.FromCentimeters(4.5),
                Height = Length.FromCentimeters(9),
            },
            ShearShapeFactor = 1,
        };

        // Act
        var result = beamCheck.MaximumShearStress;

        // Assert
        Assert.Equal(1500 / (4.5 * 9), result.KilogramsForcePerSquareCentimeter, 6);
    }

    [Fact]
    public void BeamCheck_ShearShapeFactorOfARectangle_ShouldTakeThePeak()
    {
        // Arrange
        var beamCheck = Timber(ForcePerLength.FromKilogramsForcePerCentimeter(10));

        // Act
        var result = beamCheck.MaximumShearStress;

        // Assert
        Assert.Equal(1.5 * 1500 / (4.5 * 9), result.KilogramsForcePerSquareCentimeter, 6);
    }

    [Theory]
    [InlineData("H150×75×5×7")]
    [InlineData("C100×50×5×7.5")]
    [InlineData("□100×100×3.2")]
    public void BeamCheck_ShearShapeFactorOfASteelShape_ShouldLeaveTheAverage(string name)
    {
        // Arrange
        var beamCheck = Timber(ForcePerLength.FromKilogramsForcePerCentimeter(10)) with
        {
            CrossSection = SteelConstructionManual.SteelSpecs.Presets[name].CrossSection,
        };
        var average = beamCheck with { ShearShapeFactor = 1 };

        // Act
        var result = beamCheck.MaximumShearStress;

        // Assert
        Assert.Equal(average.MaximumShearStress, result);
    }

    [Fact]
    public void BeamCheck_DeflectionLoad_ShouldTakeTheDeflectionOnlyUnderIt()
    {
        // Arrange — half the load for the deflection
        var full = Timber(ForcePerLength.FromKilogramsForcePerCentimeter(10));
        var beamCheck = full with { DeflectionLoad = ForcePerLength.FromKilogramsForcePerCentimeter(5) };

        // Act
        var result = beamCheck.MaximumDeflection;

        // Assert
        Assert.Equal(full.MaximumDeflection.Centimeters / 2, result.Centimeters, 9);
        Assert.Equal(full.MaximumBendingMoment, beamCheck.MaximumBendingMoment);
    }

    [Fact]
    public void BeamCheck_ChecksShearFalse_ShouldLeaveOutTheShearStressCheck()
    {
        // Arrange — no shear strength, which would fail a shear check
        var beamCheck = Timber(ForcePerLength.FromKilogramsForcePerCentimeter(1)) with { ChecksShear = false };

        // Act
        var result = beamCheck.SubChecks;

        // Assert
        Assert.Null(beamCheck.ShearStressCheck);
        Assert.Equal(new ICheck[] { beamCheck.BendingStressCheck, beamCheck.DeflectionCheck }, result);
        Assert.True(beamCheck.IsValid);
    }

    /// <summary>A simple 300 cm span of a 4.5 × 9 timber, held to 1 cm, strong enough in bending.</summary>
    static BeamCheck Timber(ForcePerLength load) => new()
    {
        UniformlyDistributedLoad = load,
        BeamForm = SteelConstructionManual.BeamForm.Simple,
        Length = Length.FromCentimeters(300),
        CrossSection = new RectangularCrossSection
        {
            Width = Length.FromCentimeters(4.5),
            Height = Length.FromCentimeters(9),
        },
        ElasticModulus = Pressure.FromKilogramsForcePerSquareCentimeter(1e6),
        AllowableBendingStress = Pressure.FromKilogramsForcePerSquareCentimeter(1000),
        AllowableDeflection = Length.FromCentimeters(1),
    };
}
