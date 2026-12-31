using static EngineeringFort.鋼構造建築物鋼結構設計技術規範.鋼結構容許應力設計法;

namespace EngineeringFort;

/// <summary>
/// A steel member in axial compression by allowable stress design: <see cref="Load"/> against Fa over the gross
/// section, Fa from the slenderness KL/r.
/// </summary>
public record class CompressionMemberCheck : Check
{
    [Symbol("P")]
    public virtual Force Load { get; init; }

    /// <summary>K; 1 where both ends are pinned.</summary>
    [Symbol("K")]
    public virtual double EffectiveLengthFactor { get; init; } = 1;

    [Symbol("L")]
    public virtual Length UnbracedLength { get; init; }

    /// <summary>The gross area.</summary>
    [Symbol("A")]
    public virtual Area CrossSectionalArea { get; init; }

    /// <summary>
    /// r about the axis the member buckles about, the least of its section's. A section's own moment of inertia is
    /// about its strong axis, so the caller gives r rather than this taking it from there.
    /// </summary>
    [Symbol("r")]
    public virtual Length RadiusOfGyration { get; init; }

    public virtual Steel Steel { get; init; } = new();

    /// <summary>KL/r; infinite where there is no radius of gyration, so that nothing is allowed.</summary>
    [Symbol("KL/r")]
    public virtual double SlendernessRatio => RadiusOfGyration > Length.Zero
        ? 受壓構材.細長比(EffectiveLengthFactor, UnbracedLength, RadiusOfGyration)
        : double.PositiveInfinity;

    [Symbol("C_c"), Formula("√(2π^2 E/F_y)")]
    public virtual double CriticalSlendernessRatio => 受壓構材.臨界細長比(Steel.ElasticModulus, Steel.YieldStress);

    [Symbol("F_a")]
    public virtual Pressure AllowableCompressiveStress =>
        受壓構材.容許壓應力(SlendernessRatio, Steel.ElasticModulus, Steel.YieldStress);

    [Symbol("P_a"), Formula("F_a A")]
    public virtual Force AllowableAxialForce => AllowableCompressiveStress * CrossSectionalArea;

    [Symbol("P")]
    public virtual QuantityCheck<Force> AxialForceCheck => new() { Value = Load, Limit = AllowableAxialForce };

    public override IEnumerable<ICheck> SubChecks => [AxialForceCheck];

    /// <summary>Not where nothing is allowed, even where the member carries nothing.</summary>
    public override bool IsValid => AllowableAxialForce > Force.Zero && base.IsValid;
}
