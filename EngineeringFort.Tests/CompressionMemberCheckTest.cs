namespace EngineeringFort.Tests;

/// <summary>
/// A 48.6 × 2.3 tube of A36 steel, pinned at both ends: A = 3.345 cm², r = 1.639 cm and Cc = 126.1, worked by hand.
/// </summary>
public class CompressionMemberCheckTest
{
    static readonly CircularHollowSection Tube = new()
    {
        Diameter = Length.FromMillimeters(48.6),
        Thickness = Length.FromMillimeters(2.3),
    };

    [Fact]
    public void CompressionMemberCheck_Intermediate_ShouldTakeTheInelasticFormula()
    {
        // Arrange — KL/r = 200 / 1.639 = 122.0, short of Cc
        var check = new CompressionMemberCheck
        {
            Load = Force.FromKilogramsForce(2000),
            UnbracedLength = Length.FromCentimeters(200),
            CrossSectionalArea = Tube.CrossSectionalArea,
            RadiusOfGyration = Tube.RadiusOfGyration,
        };

        // Act
        var result = check.AllowableAxialForce;

        // Assert
        Assert.Equal(122.028, check.SlendernessRatio, 3);
        Assert.Equal(702.700, check.AllowableCompressiveStress.KilogramsForcePerSquareCentimeter, 3);
        Assert.Equal(2350.871, result.KilogramsForce, 3);
        Assert.True(check.IsValid);
    }

    [Fact]
    public void CompressionMemberCheck_Slender_ShouldTakeTheElasticFormula()
    {
        // Arrange — KL/r = 500 / 1.639 = 305.1, past Cc, so Fa = 12π²E / 23(KL/r)²
        var check = new CompressionMemberCheck
        {
            Load = Force.FromKilogramsForce(2000),
            UnbracedLength = Length.FromCentimeters(500),
            CrossSectionalArea = Tube.CrossSectionalArea,
            RadiusOfGyration = Tube.RadiusOfGyration,
        };

        // Act
        var result = check.AllowableAxialForce;

        // Assert
        Assert.Equal(112.872, check.AllowableCompressiveStress.KilogramsForcePerSquareCentimeter, 3);
        Assert.Equal(377.611, result.KilogramsForce, 3);
        Assert.False(check.IsValid);
    }

    [Fact]
    public void CompressionMemberCheck_NoRadiusOfGyration_ShouldAllowNothing()
    {
        // Arrange — and carry nothing, which nothing allowed would otherwise pass
        var check = new CompressionMemberCheck
        {
            UnbracedLength = Length.FromCentimeters(200),
            CrossSectionalArea = Tube.CrossSectionalArea,
        };

        // Act
        var result = check.IsValid;

        // Assert
        Assert.Equal(Force.Zero, check.AllowableAxialForce);
        Assert.False(result);
    }
}
