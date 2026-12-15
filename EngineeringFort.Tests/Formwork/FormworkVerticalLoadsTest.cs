using EngineeringFort.Formwork;

namespace EngineeringFort.Tests.Formwork;

public class FormworkVerticalLoadsTest
{
    static readonly FormworkVerticalLoads Loads = new(
        FormworkSelfWeight: Pressure.FromKilogramsForcePerSquareCentimeter(0.005),
        ConcreteLoad: Pressure.FromKilogramsForcePerSquareCentimeter(0.12),
        ImpactLoad: Pressure.FromKilogramsForcePerSquareCentimeter(0.06),
        LiveLoad: Pressure.FromKilogramsForcePerSquareCentimeter(0.015));

    [Fact]
    public void FormworkVerticalLoads_DeadLoad_ShouldLeaveOutImpactAndLiveLoad() =>
        Assert.Equal(0.125, Loads.DeadLoad.KilogramsForcePerSquareCentimeter, 1e-9);

    [Fact]
    public void FormworkVerticalLoads_TotalLoad_ShouldAddEveryLoad() =>
        Assert.Equal(0.2, Loads.TotalLoad.KilogramsForcePerSquareCentimeter, 1e-9);
}
