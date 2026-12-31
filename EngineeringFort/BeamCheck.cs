using static EngineeringFort.SteelConstructionManual;
using static EngineeringFort.SteelConstructionManual.BeamFormulas;

namespace EngineeringFort;

public record class BeamCheck : Check
{
    [Symbol("w")]
    public virtual ForcePerLength? UniformlyDistributedLoad { get; set; }

    public virtual BeamForm BeamForm { get; set; }

    [Symbol("l")]
    public virtual Length Length { get; set; }

    public virtual ICrossSection? CrossSection { get; set; }

    [Symbol("E")]
    public virtual Pressure ElasticModulus { get; set; }

    [Symbol("F_b")]
    public virtual Pressure AllowableBendingStress { get; set; }

    [Symbol("F_v")]
    public virtual Pressure AllowableShearStress { get; set; }

    [Symbol("δ_a")]
    public virtual Length AllowableDeflection { get; set; }

    /// <summary>
    /// The load <see cref="MaximumDeflection"/> is taken under, where it is not <see cref="UniformlyDistributedLoad"/>:
    /// formwork, for one, is often held to its deflection under dead load alone.
    /// </summary>
    public virtual ForcePerLength? DeflectionLoad { get; set; }

    /// <summary>What <see cref="MaximumDeflection"/> is taken under: <see cref="DeflectionLoad"/>, if any.</summary>
    protected ForcePerLength? DeflectionUniformlyDistributedLoad => DeflectionLoad ?? UniformlyDistributedLoad;

    /// <summary>Whether the shear stress is checked; where not, there is no <see cref="ShearStressCheck"/>.</summary>
    public virtual bool ChecksShear { get; set; } = true;

    [Symbol("M")]
    public virtual Torque MaximumBendingMoment => (UniformlyDistributedLoad, BeamForm) switch
    {
        (ForcePerLength udl, BeamForm.Simple) => SimpleBeam.UniformlyDistributedLoad.Mmax(udl, Length),
        (ForcePerLength udl, BeamForm.Cantilever) => CantileverBeam.UniformlyDistributedLoad.Mmax(udl, Length),
        (ForcePerLength udl, BeamForm.Continuous) => ContinuousBeam.ThreeEqualSpans.AllSpansLoaded.Mmax(udl, Length),
        _ => new(),
    };

    /// <summary>
    /// Mmax / S
    /// </summary>
    [Symbol("f_b"), Formula("M/S")]
    public virtual Pressure MaximumBendingStress
    {
        get
        {
            if (CrossSection is null) return new();
            try
            {
                return Pressure.FromKilogramsForcePerSquareCentimeter(
                    MaximumBendingMoment.KilogramForceCentimeters /
                    CrossSection.SectionModulus.CubicCentimeters);
            }
            catch (ArgumentException)
            {
                return new();
            }
        }
    }

    [Symbol("f_b")]
    public virtual QuantityCheck<Pressure> BendingStressCheck => new()
    {
        Value = MaximumBendingStress,
        Limit = AllowableBendingStress
    };

    [Symbol("V")]
    public virtual Force MaximumShearForce => (UniformlyDistributedLoad, BeamForm) switch
    {
        (ForcePerLength udl, BeamForm.Simple) => SimpleBeam.UniformlyDistributedLoad.Vmax(udl, Length),
        (ForcePerLength udl, BeamForm.Cantilever) => CantileverBeam.UniformlyDistributedLoad.Vmax(udl, Length),
        (ForcePerLength udl, BeamForm.Continuous) => ContinuousBeam.ThreeEqualSpans.AllSpansLoaded.Vmax(udl, Length),
        _ => new(),
    };

    /// <summary>
    /// What the average shear stress is multiplied by: the section's own
    /// <see cref="ICrossSection.ShearShapeFactor"/> unless set. One checks the average.
    /// </summary>
    [Symbol("α_s")]
    public virtual double ShearShapeFactor
    {
        get => _shearShapeFactor ?? CrossSection?.ShearShapeFactor ?? 1;
        set => _shearShapeFactor = value;
    }
    double? _shearShapeFactor;

    /// <summary>
    /// Vmax / A, times <see cref="ShearShapeFactor"/>
    /// </summary>
    [Symbol("f_v"), Formula("α_s V/A_v")]
    public virtual Pressure MaximumShearStress
    {
        get
        {
            if (CrossSection is null) return new();
            try
            {
                return ShearShapeFactor * MaximumShearForce / CrossSection.ShearArea;
            }
            catch (ArgumentException)
            {
                return new();
            }
        }
    }

    [Symbol("f_v")]
    public virtual QuantityCheck<Pressure>? ShearStressCheck => ChecksShear ? new()
    {
        Value = MaximumShearStress,
        Limit = AllowableShearStress
    } : null;

    [Symbol("δ")]
    public virtual Length MaximumDeflection => (DeflectionUniformlyDistributedLoad, BeamForm, CrossSection) switch
    {
        (ForcePerLength udl, BeamForm.Simple, ICrossSection cs) =>
            SimpleBeam.UniformlyDistributedLoad.Δmax(udl, Length, ElasticModulus, cs.MomentOfInertia),
        (ForcePerLength udl, BeamForm.Cantilever, ICrossSection cs) =>
            CantileverBeam.UniformlyDistributedLoad.Δmax(udl, Length, ElasticModulus, cs.MomentOfInertia),
        (ForcePerLength udl, BeamForm.Continuous, ICrossSection cs) =>
            ContinuousBeam.ThreeEqualSpans.AllSpansLoaded.Δmax(udl, Length, ElasticModulus, cs.MomentOfInertia),
        _ => new(),
    };

    [Symbol("δ")]
    public virtual QuantityCheck<Length> DeflectionCheck => new()
    {
        Value = MaximumDeflection,
        Limit = AllowableDeflection
    };

    public override IEnumerable<ICheck> SubChecks
    {
        get
        {
            yield return BendingStressCheck;
            if (ShearStressCheck is { } shear) yield return shear;
            yield return DeflectionCheck;
        }
    }
}
