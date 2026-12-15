using static EngineeringFort.SteelConstructionManual;
using static EngineeringFort.SteelConstructionManual.BeamFormulas;

namespace EngineeringFort;

public record class BeamCheck : Check
{
    public virtual ForcePerLength? UniformlyDistributedLoad { get; set; }

    public virtual BeamForm BeamForm { get; set; }

    public virtual Length Length { get; set; }

    public virtual ICrossSection? CrossSection { get; set; }

    public virtual Pressure ElasticModulus { get; set; }

    public virtual Pressure AllowableBendingStress { get; set; }

    public virtual Pressure AllowableShearStress { get; set; }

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

    public virtual QuantityCheck<Pressure> BendingStressCheck => new()
    {
        Value = MaximumBendingStress,
        Limit = AllowableBendingStress
    };

    public virtual Force MaximumShearForce => (UniformlyDistributedLoad, BeamForm) switch
    {
        (ForcePerLength udl, BeamForm.Simple) => SimpleBeam.UniformlyDistributedLoad.Vmax(udl, Length),
        (ForcePerLength udl, BeamForm.Cantilever) => CantileverBeam.UniformlyDistributedLoad.Vmax(udl, Length),
        (ForcePerLength udl, BeamForm.Continuous) => ContinuousBeam.ThreeEqualSpans.AllSpansLoaded.Vmax(udl, Length),
        _ => new(),
    };

    public virtual double ShearStressSafetyFactor { get; set; } = 1;

    /// <summary>
    /// Vmax / A
    /// </summary>
    public virtual Pressure MaximumShearStress
    {
        get
        {
            if (CrossSection is null) return new();
            try
            {
                return ShearStressSafetyFactor * MaximumShearForce / CrossSection.ShearArea;
            }
            catch (ArgumentException)
            {
                return new();
            }
        }
    }

    public virtual QuantityCheck<Pressure>? ShearStressCheck => ChecksShear ? new()
    {
        Value = MaximumShearStress,
        Limit = AllowableShearStress
    } : null;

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
