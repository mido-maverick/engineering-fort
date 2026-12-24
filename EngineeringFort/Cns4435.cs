namespace EngineeringFort;

/// <summary>CNS 4435 一般結構用碳鋼鋼管</summary>
/// <remarks>Corresponds to JIS G 3444</remarks>
public static class Cns4435
{
    /// <summary>Fy = 235 N/mm² ≈ 2.396 tf/cm², minimum yield point</summary>
    public static readonly Steel Stk400 = new() { YieldStress = Pressure.FromNewtonsPerSquareMillimeter(235) };

    /// <summary>Fy = 355 N/mm² ≈ 3.620 tf/cm², minimum yield point</summary>
    public static readonly Steel Stk500 = new() { YieldStress = Pressure.FromNewtonsPerSquareMillimeter(355) };
}
