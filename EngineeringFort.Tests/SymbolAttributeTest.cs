using System.Reflection;
using EngineeringFort.Formwork;

namespace EngineeringFort.Tests;

public class SymbolAttributeTest
{
    static string? Symbol(Type type, string member) =>
        type.GetProperty(member)?.GetCustomAttribute<SymbolAttribute>()?.Symbol;

    [Fact]
    public void Symbol_Declared_IsRead() =>
        Assert.Equal("f_b", Symbol(typeof(BeamCheck), nameof(BeamCheck.BendingStressCheck)));

    [Fact]
    public void Symbol_Overridden_IsTheBases() =>
        Assert.Equal("p", Symbol(typeof(FormworkSheathingLayerCheck), nameof(FormworkSheathingLayerCheck.Pressure)));

    [Fact]
    public void Symbol_InterfaceDefault_IsNone() =>
        Assert.Null(Symbol(typeof(RectangularCrossSection), nameof(ICrossSection.ShearArea)));
}
