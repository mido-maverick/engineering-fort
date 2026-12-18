using static EngineeringFort.SteelConstructionManual.SteelSpecs;

namespace EngineeringFort.Tests;

public class SteelSpecsTest
{
    [Theory]
    [InlineData("□100×100×2.0", 7.84, 125.54, 25.11, 6.15)]
    [InlineData("□75×125×2.0", 7.84, 172.53, 27.60, 6.15)]
    public void Presets_SharpCorneredTube_ShouldMatchTheOfficeFigures(
        string name, double area, double momentOfInertia, double sectionModulus, double weight)
    {
        // Act
        var tube = Presets[name];

        // Assert
        Assert.Equal(area, tube.CrossSection.CrossSectionalArea.SquareCentimeters, 2);
        Assert.Equal(momentOfInertia, tube.CrossSection.MomentOfInertia.CentimetersToTheFourth, 2);
        Assert.Equal(sectionModulus, tube.CrossSection.SectionModulus.CubicCentimeters, 2);
        Assert.Equal(weight, tube.WeightPerLength.KilogramsForcePerMeter, 2);
    }
}
