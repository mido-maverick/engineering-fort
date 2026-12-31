using EngineeringFort.Formwork;
using UnitsNet;
using static EngineeringFort.SteelConstructionManual;

namespace EngineeringFort.Tests.Formwork;

public class FormworkLayerCheckTest
{
    public static IEnumerable<object[]> MaximumDeflectionTestData =>
    [
        [
            Length.FromCentimeters(0.15517),
            Pressure.FromKilogramsForcePerSquareCentimeter(0.345),
            Length.FromCentimeters(1.0),
            Length.FromCentimeters(26.4),
            Length.FromCentimeters(1.5),
            new 木構造建築物設計及施工技術規範.材料及容許應力.合板()
        ],
        [
            Length.FromCentimeters(0.13507),
            Pressure.FromKilogramsForcePerSquareCentimeter(0.483),
            Length.FromCentimeters(1.0),
            Length.FromCentimeters(25.5),
            Length.FromCentimeters(1.5),
            new 木構造建築物設計及施工技術規範.材料及容許應力.木材() { 樹種 = 木構造建築物設計及施工技術規範.材料及容許應力.樹種.柳桉 }
        ],
        [
            Length.FromCentimeters(0.18994),
            Pressure.FromKilogramsForcePerSquareCentimeter(0.35455),
            Length.FromCentimeters(1.0),
            Length.FromCentimeters(30.0),
            Length.FromCentimeters(1.5),
            new 木構造建築物設計及施工技術規範.材料及容許應力.木材() { 樹種 = 木構造建築物設計及施工技術規範.材料及容許應力.樹種.柳桉 }
        ]
    ];

    [Theory]
    [MemberData(nameof(MaximumDeflectionTestData))]
    public void FormworkSheathingLayerCheck_MaximumDeflection_ShouldBeCorrect(
        Length expextedMaxDeflection, Pressure pressure, Length unitStripWidth,
        Length supportSpacing, Length thickness, IFormworkSheathingMaterial formworkSheathingMaterial)
    {
        // Arrange
        var check = new FormworkSheathingLayerCheck()
        {
            Pressure = pressure,
            UnitStripWidth = unitStripWidth,
            SupportSpacing = supportSpacing,
        };
        check.FormworkComponent.Thickness = thickness;
        check.FormworkComponent.Material = formworkSheathingMaterial;

        // Act
        var span = check.SpanBeamCheck;

        // Assert
        Assert.NotNull(span);
        Assert.Equal(expextedMaxDeflection.Centimeters, span.MaximumDeflection.Centimeters, 5);
    }

    [Fact]
    public void FormworkSheathingLayerCheck_NoCantilever_ShouldCheckTheSpan()
    {
        // Arrange
        var check = Plywood();

        // Act
        var result = check.SubChecks;

        // Assert
        Assert.Null(check.CantileverBeamCheck);
        Assert.NotNull(check.SpanBeamCheck);
        Assert.Equal(new ICheck[] { check.SpanBeamCheck }, result);
    }

    [Fact]
    public void FormworkSheathingLayerCheck_Cantilever_ShouldCheckBothSpans()
    {
        // Arrange — wL²/2 = 0.345 × 10² / 2
        var check = Plywood() with { CantileverLength = Length.FromCentimeters(10) };

        // Act
        var result = check.SubChecks;

        // Assert
        Assert.NotNull(check.SpanBeamCheck);
        Assert.NotNull(check.CantileverBeamCheck);
        Assert.Equal(new ICheck[] { check.SpanBeamCheck, check.CantileverBeamCheck }, result);
        Assert.Equal(17.25, check.CantileverBeamCheck.MaximumBendingMoment.KilogramForceCentimeters, 9);
    }

    [Fact]
    public void FormworkSheathingLayerCheck_NoSpanBeamForm_ShouldOnlyCantilever()
    {
        // Arrange
        var check = Plywood() with { CantileverLength = Length.FromCentimeters(10), SpanBeamForm = null };

        // Act
        var result = check.SubChecks;

        // Assert
        Assert.Null(check.SpanBeamCheck);
        Assert.NotNull(check.CantileverBeamCheck);
        Assert.Equal(new ICheck[] { check.CantileverBeamCheck }, result);
    }

    [Fact]
    public void FormworkSheathingLayerCheck_NoSpanBeamFormNorCantilever_ShouldNotBeValid()
    {
        // Arrange
        var check = Plywood() with { SpanBeamForm = null };

        // Act
        var result = check.IsValid;

        // Assert
        Assert.Empty(check.SubChecks);
        Assert.False(result);
    }

    [Fact]
    public void FormworkSheathingLayerCheck_SpanBeamForm_ShouldCheckTheSpanAsIt()
    {
        // Arrange
        var check = Plywood() with { SpanBeamForm = BeamForm.Continuous };

        // Act
        var result = check.SpanBeamCheck;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(BeamForm.Continuous, result.BeamForm);
    }

    [Fact]
    public void FormworkSheathingLayerCheck_CantileverSpanBeamForm_ShouldThrow()
    {
        // Arrange
        var check = Plywood();

        // Act
        Action act = () => check.SpanBeamForm = BeamForm.Cantilever;

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void FormworkSheathingLayerCheck_DeflectionPressure_ShouldTakeTheDeflectionOnlyUnderIt()
    {
        // Arrange
        var check = Plywood();
        var halved = check with { DeflectionPressure = check.Pressure / 2 };

        // Act
        var result = halved.SpanBeamCheck;

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(check.SpanBeamCheck);
        Assert.Equal(check.SpanBeamCheck.MaximumDeflection.Centimeters / 2, result.MaximumDeflection.Centimeters, 9);
        Assert.Equal(check.SpanBeamCheck.MaximumBendingStress, result.MaximumBendingStress);
    }

    [Fact]
    public void FormworkSheathingLayerCheck_ChecksShearFalse_ShouldLeaveOutTheShearStressCheck()
    {
        // Arrange
        var check = Plywood() with { ChecksShear = false };

        // Act
        var span = check.SpanBeamCheck;

        // Assert
        Assert.NotNull(span);
        Assert.Null(span.ShearStressCheck);
    }

    [Fact]
    public void FormworkLayerCheck_ShearShapeFactor_ShouldReachEachSpan()
    {
        // Arrange
        var sheathing = Plywood() with
        {
            CantileverLength = Length.FromCentimeters(10),
            ShearShapeFactor = 1.5,
        };
        var support = SteelJoist() with { Orientation = Orientation.Vertical, ShearShapeFactor = 1.5 };

        // Act
        var spans = sheathing.SubChecks.Concat(support.SubChecks).Cast<BeamCheck>().ToArray();

        // Assert
        Assert.Equal(4, spans.Length);
        Assert.All(spans, span => Assert.Equal(1.5, span.ShearShapeFactor));
    }

    /// <summary>The first deflection case: 1.5 cm plywood on supports 26.4 cm apart.</summary>
    static FormworkSheathingLayerCheck Plywood() => new()
    {
        Pressure = Pressure.FromKilogramsForcePerSquareCentimeter(0.345),
        UnitStripWidth = Length.FromCentimeters(1.0),
        SupportSpacing = Length.FromCentimeters(26.4),
        FormworkComponent = new()
        {
            Thickness = Length.FromCentimeters(1.5),
            Material = new 木構造建築物設計及施工技術規範.材料及容許應力.合板(),
        },
    };

    [Fact]
    public void FormworkSupportLayerCheck_AssignedComponent_ShouldCarryItsCrossSection()
    {
        // Arrange
        var (name, beam) = SteelConstructionManual.SteelSpecs.Presets.First();
        var steel = new Steel();
        var check = new FormworkSupportLayerCheck
        {
            FormworkComponent = new FormworkSupport
            {
                Name = name,
                Material = steel,
                CrossSection = beam.CrossSection,
            },
        };

        // Act
        var beamCheck = check.SpanBeamCheck;

        // Assert
        Assert.Same(beam.CrossSection, beamCheck.CrossSection);
        Assert.Equal(steel.ElasticModulus, beamCheck.ElasticModulus);
    }

    [Fact]
    public void FormworkSupportLayerCheck_SpanBeamForm_ShouldCheckTheSpanAsIt()
    {
        // Arrange
        var check = SteelJoist() with { SpanBeamForm = BeamForm.Simple };

        // Act
        var result = check.SpanBeamCheck;

        // Assert
        Assert.Equal(BeamForm.Simple, result.BeamForm);
    }

    [Fact]
    public void FormworkSupportLayerCheck_CantileverSpanBeamForm_ShouldThrow()
    {
        // Arrange
        var check = SteelJoist();

        // Act
        Action act = () => check.SpanBeamForm = BeamForm.Cantilever;

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void FormworkSupportLayerCheck_DeflectionPressure_ShouldTakeTheDeflectionOnlyUnderIt()
    {
        // Arrange
        var check = SteelJoist();
        var halved = check with { DeflectionPressure = check.Pressure / 2 };

        // Act
        var result = halved.SpanBeamCheck;

        // Assert
        Assert.Equal(
            check.SpanBeamCheck.MaximumDeflection.Centimeters / 2, result.MaximumDeflection.Centimeters, 9);
        Assert.Equal(check.SpanBeamCheck.MaximumBendingStress, result.MaximumBendingStress);
    }

    [Fact]
    public void FormworkSupportLayerCheck_ChecksShearFalse_ShouldLeaveOutTheShearStressCheck()
    {
        // Arrange
        var check = SteelJoist() with { ChecksShear = false };

        // Act
        var result = check.SpanBeamCheck.ShearStressCheck;

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void FormworkSupportLayerCheck_NewBeamCheck_ShouldStartEachSpan()
    {
        // Arrange
        var check = new OwnFormulasLayerCheck(SteelJoist()) { Orientation = Orientation.Vertical };

        // Act
        var result = check.SubChecks.ToArray();

        // Assert
        Assert.Equal(2, result.Length);
        Assert.All(result, span => Assert.IsType<OwnFormulasBeamCheck>(span));
    }

    [Fact]
    public void FormworkSheathingLayerCheck_NewBeamCheck_ShouldStartEachSpan()
    {
        // Arrange
        var check = new OwnFormulasSheathingLayerCheck(Plywood()) { CantileverLength = Length.FromCentimeters(10) };

        // Act
        var result = check.SubChecks.ToArray();

        // Assert
        Assert.Equal(2, result.Length);
        Assert.All(result, span => Assert.IsType<OwnFormulasBeamCheck>(span));
    }

    static FormworkSupportLayerCheck SteelJoist()
    {
        var (name, beam) = SteelConstructionManual.SteelSpecs.Presets.First();
        return new()
        {
            Pressure = Pressure.FromKilogramsForcePerSquareCentimeter(0.1),
            TributaryWidth = Length.FromCentimeters(40),
            SupportSpacing = Length.FromCentimeters(90),
            CantileverLength = Length.FromCentimeters(20),
            FormworkComponent = new FormworkSupport
            {
                Name = name,
                Material = new Steel(),
                CrossSection = beam.CrossSection,
            },
        };
    }

    record class OwnFormulasBeamCheck : BeamCheck;

    record class OwnFormulasLayerCheck : FormworkSupportLayerCheck
    {
        public OwnFormulasLayerCheck(FormworkSupportLayerCheck original) : base(original) { }

        protected override BeamCheck NewBeamCheck() => new OwnFormulasBeamCheck();
    }

    record class OwnFormulasSheathingLayerCheck : FormworkSheathingLayerCheck
    {
        public OwnFormulasSheathingLayerCheck(FormworkSheathingLayerCheck original) : base(original) { }

        protected override BeamCheck NewBeamCheck() => new OwnFormulasBeamCheck();
    }
}
