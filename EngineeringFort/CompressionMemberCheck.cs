using static EngineeringFort.鋼構造建築物鋼結構設計技術規範.鋼結構容許應力設計法;

namespace EngineeringFort;

/// <summary>
/// A steel member in axial compression by allowable stress design: <see cref="Load"/> against Fa over the gross
/// section, Fa from the slenderness KL/r.
/// </summary>
public record class CompressionMemberCheck : Check
{
    public virtual Force Load { get; init; }

    /// <summary>K; 1 where both ends are pinned.</summary>
    public virtual double EffectiveLengthFactor { get; init; } = 1;

    public virtual Length UnbracedLength { get; init; }

    /// <summary>The gross area.</summary>
    public virtual Area CrossSectionalArea { get; init; }

    /// <summary>
    /// r about the axis the member buckles about, the least of its section's. A section's own moment of inertia is
    /// about its strong axis, so the caller gives r rather than this taking it from there.
    /// </summary>
    public virtual Length RadiusOfGyration { get; init; }

    public virtual Steel Steel { get; init; } = new();

    /// <summary>KL/r; infinite where there is no radius of gyration, so that nothing is allowed.</summary>
    public virtual double SlendernessRatio => RadiusOfGyration > Length.Zero
        ? 受壓構材.細長比(EffectiveLengthFactor, UnbracedLength, RadiusOfGyration)
        : double.PositiveInfinity;

    public virtual double CriticalSlendernessRatio => 受壓構材.臨界細長比(Steel.E, Steel.Fy);

    public virtual Pressure AllowableCompressiveStress =>
        受壓構材.容許壓應力(SlendernessRatio, Steel.E, Steel.Fy);

    public virtual Force AllowableAxialForce => AllowableCompressiveStress * CrossSectionalArea;

    public virtual QuantityCheck<Force> AxialForceCheck => new() { Value = Load, Limit = AllowableAxialForce };

    public override IEnumerable<ICheck> SubChecks => [AxialForceCheck];

    /// <summary>Not where nothing is allowed, even where the member carries nothing.</summary>
    public override bool IsValid => AllowableAxialForce > Force.Zero && base.IsValid;
}
