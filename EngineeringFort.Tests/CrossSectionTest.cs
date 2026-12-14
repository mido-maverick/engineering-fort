using UnitsNet;

namespace EngineeringFort.Tests;

public class CrossSectionTest
{
    [Fact]
    public void RectangularCrossSection_Calculations_ShouldBeCorrect()
    {
        // Arrange
        var width = Length.FromMeters(0.12);
        var height = Length.FromMeters(0.24);

        // Act
        var crossSectionalArea = RectangularCrossSection.CalculateCrossSectionalArea(width, height);
        var sectionModulus = RectangularCrossSection.CalculateSectionModulus(width, height);
        var momentOfInertia = RectangularCrossSection.CalculateMomentOfInertia(width, height);

        // Assert
        Assert.Equal(2.88E-2, crossSectionalArea.SquareMeters, 6);
        Assert.Equal(1.152E-3, sectionModulus.CubicMeters, 6);
        Assert.Equal(1.3824E8, momentOfInertia.MillimetersToTheFourth, 6);
    }

    /// <summary>A 48.6 × 2.3 tube, as Nippon Steel's construction handbook tables it.</summary>
    [Fact]
    public void CircularHollowSection_ScaffoldTube_MatchesSteelTable()
    {
        var tube = new CircularHollowSection
        {
            Diameter = Length.FromMillimeters(48.6),
            Thickness = Length.FromMillimeters(2.3),
        };

        Assert.Equal(3.345, tube.CrossSectionalArea.SquareCentimeters, 0.001);
        Assert.Equal(8.99, tube.MomentOfInertia.CentimetersToTheFourth, 0.005);
        Assert.Equal(3.70, tube.SectionModulus.CubicCentimeters, 0.005);
        Assert.Equal(1.64, tube.RadiusOfGyration.Centimeters, 0.005);
    }
}
