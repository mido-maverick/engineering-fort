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

    public static TheoryData<string, Steel> Grades => new()
    {
        { "H150×75×5×7", Steel.A36 },
        { "H200×100×5.5×8", Steel.A36 },
        { "C100×50×5×7.5", Steel.A36 },
        { "□100×100×3.2", Cns7141.Stkr400 },
        { "□100×100×2.0", Steel.鋼結構設計手冊 },
        { "□75×125×2.0", Steel.鋼結構設計手冊 },
    };

    [Theory]
    [MemberData(nameof(Grades))]
    public void Presets_Material_ShouldBeTheGradeOfTheShape(string name, Steel grade)
    {
        // Act
        var material = Presets[name].Material;

        // Assert
        Assert.Equal(grade, material);
    }

    [Fact]
    public void Steel_Default_ShouldBeA36()
    {
        // Act
        var steel = new Steel();

        // Assert
        Assert.Equal(Steel.A36, steel);
    }
}
