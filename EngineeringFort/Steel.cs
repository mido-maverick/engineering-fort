namespace EngineeringFort;

public record class Steel : IMaterial, Formwork.IFormworkSupportMaterial
{
    // Ahead of the grades, which are made from it.
    static readonly Pressure A36YieldPoint = Pressure.FromKilopoundsForcePerSquareInch(36);

    /// <summary>Elastic modulus</summary>
    public Pressure E { get; init; } = Pressure.FromTonnesForcePerSquareCentimeter(2.04e3);

    /// <summary>Yield strength, by default <see cref="A36"/>'s</summary>
    public Pressure Fy { get; init; } = A36YieldPoint;

    public Pressure AllowableBendingStress() =>
        鋼構造建築物鋼結構設計技術規範.鋼結構容許應力設計法.受拉構材.容許拉應力(Fy); // Fb ≈ Ft

    public Pressure AllowableShearStress() =>
        鋼構造建築物鋼結構設計技術規範.鋼結構容許應力設計法.撓曲構材.容許剪應力(Fy);

    public Pressure ElasticModulus() => E;

    /// <summary>
    ///     ASTM A36/A36M carbon structural steel: Fy = 36 ksi [250 MPa] ≈ 2.531 tf/cm², minimum yield point
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             <see href="https://store.astm.org/a0036_a0036m-19.html">
    ///                 ASTM A36/A36M-19: Standard Specification for Carbon Structural Steel
    ///             </see>
    ///         </item>
    ///         <item>
    ///             <see href="https://www.astm.org/Standards/A36.htm">
    ///                 ASTM A36/A36M, latest edition
    ///             </see>
    ///         </item>
    ///     </list>
    /// </remarks>
    public static readonly Steel A36 = new() { Fy = A36YieldPoint };

    /// <summary>
    ///     鋼結構設計手冊: Fy = 2.52 tf/cm² ≈ 247 N/mm², nominal yield strength
    /// </summary>
    public static readonly Steel 鋼結構設計手冊 =
        new() { Fy = Pressure.FromTonnesForcePerSquareCentimeter(2.52) };

    /// <summary>
    ///     JIS G 3466 STKR400 (CNS 7141 STKR400) cold-formed square and rectangular steel tube:
    ///     Fy = 245 N/mm² ≈ 2.498 tf/cm², minimum yield point
    /// </summary>
    /// <remarks>
    ///     <see href="https://www.ns-kenzai.co.jp/pdf/a1/a1_4.pdf">
    ///         日鉄建材: 一般構造用角形鋼管 STKR
    ///     </see>
    /// </remarks>
    public static readonly Steel STKR400 = new() { Fy = Pressure.FromNewtonsPerSquareMillimeter(245) };
}
