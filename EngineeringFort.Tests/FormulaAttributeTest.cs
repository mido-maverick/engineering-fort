using System.Reflection;

namespace EngineeringFort.Tests;

public class FormulaAttributeTest
{
    record class Derived : BeamCheck
    {
        public override Pressure MaximumBendingStress => base.MaximumBendingStress;
    }

    [Fact]
    public void Formula_Overridden_IsTheBases()
    {
        var property = typeof(Derived).GetProperty(nameof(BeamCheck.MaximumBendingStress));

        Assert.Equal("M/S", property?.GetCustomAttribute<FormulaAttribute>()?.Formula);
    }

    /// <summary>π(D − t)t, for the reader, is π(D² − d²)/4, as the area is worked out.</summary>
    [Fact]
    public void Formula_CircularHollowSectionArea_IsWhatIsWorkedOut()
    {
        var tube = new CircularHollowSection
        {
            Diameter = Length.FromMillimeters(60.5),
            Thickness = Length.FromMillimeters(2.3),
        };

        Assert.Equal(Math.PI * (60.5 - 2.3) * 2.3, tube.CrossSectionalArea.SquareMillimeters, 6);
    }
}
