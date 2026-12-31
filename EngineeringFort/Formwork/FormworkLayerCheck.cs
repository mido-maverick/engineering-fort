using static EngineeringFort.SteelConstructionManual;

namespace EngineeringFort.Formwork;

public abstract record class FormworkLayerCheck : Check
{
    [Symbol("p")]
    public virtual Pressure Pressure { get; set; }
}

public abstract record class FormworkLayerCheck<T> : FormworkLayerCheck where T : FormworkComponent, new()
{
    /// <summary>The component this layer is checked for.</summary>
    public virtual T FormworkComponent { get; init; } = new();
}

/// <summary>
/// A sheathing checked as a strip <see cref="UnitStripWidth"/> wide: a <see cref="SpanBeamForm"/> beam between the
/// members behind it and, where given, cantilevering <see cref="CantileverLength"/> past the outer ones.
/// </summary>
/// <remarks>Each span is a <see cref="BeamCheck"/>, as each of <see cref="FormworkSupportLayerCheck"/>'s is.</remarks>
public record class FormworkSheathingLayerCheck : FormworkLayerCheck<FormworkSheathing>
{
    public override FormworkSheathing FormworkComponent { get => base.FormworkComponent; init => base.FormworkComponent = value; }

    [Symbol("b")]
    public virtual Length UnitStripWidth { get; set; }

    [Symbol("l")]
    public virtual Length SupportSpacing { get; set; }

    /// <summary>
    /// From the outer supports to the sheathing's edge; <see langword="null"/> where it ends on them.
    /// </summary>
    public virtual Length? CantileverLength { get; set; }

    /// <summary>
    /// The form of the span between supports; <see langword="null"/> where a single support carries the sheathing,
    /// so that it has none. Never <see cref="BeamForm.Cantilever"/>: the cantilevers are
    /// <see cref="CantileverLength"/>'s.
    /// </summary>
    public virtual BeamForm? SpanBeamForm
    {
        get;
        set => field = value is BeamForm.Cantilever
            ? throw new ArgumentOutOfRangeException(
                nameof(value), value, "A span between supports does not cantilever.")
            : value;
    } = BeamForm.Simple;

    [Symbol("A"), Formula("bt")]
    public virtual Area UnitStripCrossSectionalArea =>
        RectangularCrossSection.CalculateCrossSectionalArea(UnitStripWidth, FormworkComponent.Thickness);

    [Symbol("S"), Formula("bt^2/6")]
    public virtual Volume UnitStripSectionModulus =>
        RectangularCrossSection.CalculateSectionModulus(UnitStripWidth, FormworkComponent.Thickness);

    [Symbol("I"), Formula("bt^3/12")]
    public virtual AreaMomentOfInertia UnitStripMomentOfInertia =>
        RectangularCrossSection.CalculateMomentOfInertia(UnitStripWidth, FormworkComponent.Thickness);

    public override Pressure Pressure { get => base.Pressure; set => base.Pressure = value; }

    [Symbol("w"), Formula("pb")]
    public virtual ForcePerLength UniformlyDistributedLoad => Pressure * UnitStripWidth;

    /// <summary>
    /// The pressure the deflection is taken under, where it is not <see cref="Pressure"/>: formwork, for one, is
    /// often held to its deflection under dead load alone.
    /// </summary>
    public virtual Pressure? DeflectionPressure { get; set; }

    /// <inheritdoc cref="BeamCheck.ChecksShear"/>
    public virtual bool ChecksShear { get; set; } = true;

    /// <inheritdoc cref="BeamCheck.ShearShapeFactor"/>
    [Symbol("α_s")]
    public virtual double ShearShapeFactor { get; set; } = new RectangularCrossSection().ShearShapeFactor;

    [Symbol("δ_a")]
    public virtual Length AllowableDeflection { get; set; }

    /// <summary>The span between supports; <see langword="null"/> without <see cref="SpanBeamForm"/>.</summary>
    public virtual BeamCheck? SpanBeamCheck => SpanBeamForm is { } form ? Beam(form, SupportSpacing) : null;

    public virtual BeamCheck? CantileverBeamCheck =>
        CantileverLength is { } length ? Beam(BeamForm.Cantilever, length) : null;

    public override IEnumerable<ICheck> SubChecks =>
        new[] { SpanBeamCheck, CantileverBeamCheck }.OfType<BeamCheck>();

    /// <summary>Not where there is no span to check: neither <see cref="SpanBeamForm"/> nor a cantilever.</summary>
    public override bool IsValid => SubChecks.Any() && base.IsValid;

    /// <summary>
    /// The check each of the layer's spans starts from: a <see cref="BeamCheck"/>, or one with formulas of its own.
    /// </summary>
    protected virtual BeamCheck NewBeamCheck() => new();

    /// <summary>Made anew each time, since the pressure is set on a layer after it is made.</summary>
    BeamCheck Beam(BeamForm form, Length length)
    {
        var check = NewBeamCheck();
        check.UniformlyDistributedLoad = UniformlyDistributedLoad;
        check.DeflectionLoad = DeflectionPressure * UnitStripWidth;
        check.ChecksShear = ChecksShear;
        check.BeamForm = form;
        check.Length = length;
        check.CrossSection = new RectangularCrossSection
        {
            Width = UnitStripWidth,
            Height = FormworkComponent.Thickness,
        };
        check.ElasticModulus = FormworkComponent.ElasticModulus ?? Pressure.Zero;
        check.ShearShapeFactor = ShearShapeFactor;
        check.AllowableBendingStress = FormworkComponent.AllowableBendingStress ?? Pressure.Zero;
        check.AllowableShearStress = FormworkComponent.AllowableShearStress ?? Pressure.Zero;
        check.AllowableDeflection = AllowableDeflection;
        return check;
    }
}

public record class FormworkSupportLayerCheck : FormworkLayerCheck<FormworkSupport>
{
    public override FormworkSupport FormworkComponent { get => base.FormworkComponent; init => base.FormworkComponent = value; }

    public Orientation Orientation { get; set; }

    public virtual Length TributaryWidth { get; set; }

    [Symbol("l")]
    public virtual Length SupportSpacing { get; set; }

    public virtual Length CantileverLength { get; set; }

    /// <summary>
    /// The form of the span between supports. Never <see cref="BeamForm.Cantilever"/>: the cantilever is
    /// <see cref="BottomCantileverBeamCheck"/>'s.
    /// </summary>
    public virtual BeamForm SpanBeamForm
    {
        get;
        set => field = value is BeamForm.Cantilever
            ? throw new ArgumentOutOfRangeException(
                nameof(value), value, "A span between supports does not cantilever.")
            : value;
    } = BeamForm.Continuous;

    public override Pressure Pressure { get => base.Pressure; set => base.Pressure = value; }

    [Symbol("w")]
    public virtual ForcePerLength UniformlyDistributedLoad => Pressure * TributaryWidth;

    /// <inheritdoc cref="FormworkSheathingLayerCheck.DeflectionPressure"/>
    public virtual Pressure? DeflectionPressure { get; set; }

    /// <inheritdoc cref="BeamCheck.ChecksShear"/>
    public virtual bool ChecksShear { get; set; } = true;

    /// <inheritdoc cref="BeamCheck.ShearShapeFactor"/>
    [Symbol("α_s")]
    public virtual double ShearShapeFactor
    {
        get => _shearShapeFactor ?? FormworkComponent.CrossSection.ShearShapeFactor;
        set => _shearShapeFactor = value;
    }
    double? _shearShapeFactor;

    /// <summary>The span between supports, as a <see cref="SpanBeamForm"/> beam.</summary>
    public virtual BeamCheck SpanBeamCheck => Beam(SpanBeamForm, SupportSpacing);

    public virtual BeamCheck? BottomCantileverBeamCheck =>
        Orientation is Orientation.Vertical ? Beam(BeamForm.Cantilever, CantileverLength) : null;

    public override IEnumerable<ICheck> SubChecks =>
        new[] { SpanBeamCheck, BottomCantileverBeamCheck }.OfType<BeamCheck>();

    /// <summary>
    /// The check each of the layer's spans starts from: a <see cref="BeamCheck"/>, or one with formulas of its own.
    /// </summary>
    protected virtual BeamCheck NewBeamCheck() => new();

    /// <summary>Made anew each time, since the pressure is set on a layer after it is made.</summary>
    BeamCheck Beam(BeamForm form, Length length)
    {
        var check = NewBeamCheck();
        check.UniformlyDistributedLoad = UniformlyDistributedLoad;
        check.DeflectionLoad = DeflectionPressure * TributaryWidth;
        check.ChecksShear = ChecksShear;
        check.BeamForm = form;
        check.Length = length;
        check.CrossSection = FormworkComponent.CrossSection;
        check.ElasticModulus = FormworkComponent.ElasticModulus ?? Pressure.Zero;
        check.ShearShapeFactor = ShearShapeFactor;
        check.AllowableBendingStress = FormworkComponent.AllowableBendingStress ?? Pressure.Zero;
        check.AllowableShearStress = FormworkComponent.AllowableShearStress ?? Pressure.Zero;
        check.AllowableDeflection = FormworkComponent.AllowableDeflection;
        return check;
    }
}

public record class FormworkTieRodLayerCheck : FormworkLayerCheck<FormworkTieRod>
{
    public override FormworkTieRod FormworkComponent { get => base.FormworkComponent; init => base.FormworkComponent = value; }

    public virtual Length HorizontalSpacing { get; set; }

    public virtual Length VerticalSpacing { get; set; }

    public virtual Length TributaryWidth => HorizontalSpacing;

    public virtual Length TributaryHeight => VerticalSpacing;

    public virtual Area TributaryArea => TributaryWidth * TributaryHeight;

    public override Pressure Pressure { get => base.Pressure; set => base.Pressure = value; }

    /// <summary>
    /// Maximum force applied on each tie rod
    /// </summary>
    public virtual Force MaximumAppliedForce => Pressure * TributaryArea;

    public virtual QuantityCheck<Force> AppliedForceCheck => new()
    {
        Value = MaximumAppliedForce,
        Limit = FormworkComponent.AllowableTensileForce
    };

    public override IEnumerable<ICheck> SubChecks
    {
        get
        {
            yield return AppliedForceCheck;
        }
    }
}
