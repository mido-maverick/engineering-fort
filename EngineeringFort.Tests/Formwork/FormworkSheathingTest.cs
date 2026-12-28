using EngineeringFort.Formwork;
using UnitsNet;
using static EngineeringFort.木構造建築物設計及施工技術規範.材料及容許應力;

namespace EngineeringFort.Tests.Formwork;

public class FormworkSheathingTest
{
    /// <summary>
    /// Figures from tables 4.6-1 and 4.6-6 of the timber code. They catch the tensile column or the
    /// other grain direction taken for bending, a grade ignored, and a short-term factor left out.
    /// </summary>
    [Theory]
    [InlineData(合板等級.A, 120)]
    [InlineData(合板等級.B, 110)]
    [InlineData(合板等級.C, 100)]
    public void Plywood_AlongFaceGrain_ShouldTakeBendingColumn(合板等級 grade, double bendingStress)
    {
        var sheathing = Plywood(1.5, grade);

        Assert.Equal(
            bendingStress, sheathing.AllowableBendingStress?.KilogramsForcePerSquareCentimeter ?? double.NaN, 6);
        Assert.Equal(
            50_000, sheathing.ElasticModulus?.KilogramsForcePerSquareCentimeter ?? double.NaN, 6);
    }

    /// <summary>
    /// Catches a neighbouring row taken for a thickness the tables leave out.
    /// </summary>
    [Fact]
    public void Plywood_OtherThickness_ShouldAllowNothing()
    {
        var sheathing = Plywood(1.6, 合板等級.B);

        Assert.Equal(0, sheathing.AllowableBendingStress?.KilogramsForcePerSquareCentimeter);
        Assert.Equal(0, sheathing.ElasticModulus?.KilogramsForcePerSquareCentimeter);
    }

    static FormworkSheathing Plywood(double thickness, 合板等級 grade) => new()
    {
        Material = new 合板 { 等級 = grade },
        Thickness = Length.FromCentimeters(thickness),
    };
}
