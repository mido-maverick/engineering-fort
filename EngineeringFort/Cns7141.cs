namespace EngineeringFort;

/// <summary>CNS 7141 一般結構用正方形及矩形碳鋼鋼管</summary>
/// <remarks>Corresponds to JIS G 3466</remarks>
public static class Cns7141
{
    /// <summary>Fy = 245 N/mm² ≈ 2.498 tf/cm², minimum yield point</summary>
    public static readonly Steel Stkr400 = new() { YieldStress = Pressure.FromNewtonsPerSquareMillimeter(245) };
}
