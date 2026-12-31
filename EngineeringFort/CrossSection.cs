namespace EngineeringFort;

public interface ICrossSection
{
    Area CrossSectionalArea { get; }
    Volume SectionModulus { get; }
    AreaMomentOfInertia MomentOfInertia { get; }

    /// <summary>
    /// The area the shear force is averaged over. A solid section takes all of it — which is what
    /// <see cref="ShearShapeFactor"/> assumes of a rectangle — so that is the default. A steel
    /// shape carries its shear in the web, and overrides this with the web alone.
    /// </summary>
    Area ShearArea => CrossSectionalArea;

    /// <summary>
    /// The peak shear stress over the average on <see cref="ShearArea"/>. One unless the section says
    /// otherwise: a steel shape's allowable stress is set against the average over its web, and a
    /// round tube's <see cref="ShearArea"/> already allows for its peak.
    /// </summary>
    double ShearShapeFactor => 1;
}

/// <summary>
/// A solid rectangle (IfcRectangleProfileDef,
/// <see cref="Width"/> its XDim and <see cref="Height"/> its YDim).
/// </summary>
public record class RectangularCrossSection : ICrossSection
{
    public static Area CalculateCrossSectionalArea(Length w, Length h) => w * h;
    public static Volume CalculateSectionModulus(Length w, Length h) => w * h * h / 6;
    public static AreaMomentOfInertia CalculateMomentOfInertia(Length w, Length h) => // w * h * h * h / 12
        AreaMomentOfInertia.FromMetersToTheFourth(w.Meters * Pow(h.Meters, 3) / 12);

    [Symbol("b")]
    public Length Width { get; set; }
    [Symbol("h")]
    public Length Height { get; set; }
    [Symbol("A"), Formula("bh")]
    public Area CrossSectionalArea => CalculateCrossSectionalArea(Width, Height);
    [Symbol("S"), Formula("bh^2/6")]
    public Volume SectionModulus => CalculateSectionModulus(Width, Height);
    [Symbol("I"), Formula("bh^3/12")]
    public AreaMomentOfInertia MomentOfInertia => CalculateMomentOfInertia(Width, Height);

    /// <summary>The shear stress is parabolic over the depth, τmax = VQ / Ib = 1.5 V / A.</summary>
    [Symbol("α_s")]
    public double ShearShapeFactor => 1.5;
}

public record class HSection : ICrossSection
{
    [Symbol("A")]
    public Area CrossSectionalArea { get; init; }
    [Symbol("S")]
    public Volume SectionModulus { get; init; }
    [Symbol("I")]
    public AreaMomentOfInertia MomentOfInertia { get; init; }

    [Symbol("h")]
    public required Length Height { get; init; }

    [Symbol("t_w")]
    public required Length WebThickness { get; init; }

    /// <summary>The area steel's allowable shear stress is set against.</summary>
    [Symbol("A_w"), Formula("ht_w")]
    public Area ShearArea => Height * WebThickness;
}

/// <summary>
/// A channel, its flanges without lips (IfcUShapeProfileDef, <see cref="Height"/> its Depth and
/// <see cref="WebThickness"/> its WebThickness).
/// </summary>
public record class CSection : ICrossSection
{
    [Symbol("A")]
    public Area CrossSectionalArea { get; init; }
    [Symbol("S")]
    public Volume SectionModulus { get; init; }
    [Symbol("I")]
    public AreaMomentOfInertia MomentOfInertia { get; init; }

    [Symbol("h")]
    public required Length Height { get; init; }

    [Symbol("t_w")]
    public required Length WebThickness { get; init; }

    /// <inheritdoc cref="HSection.ShearArea"/>
    [Symbol("A_w"), Formula("ht_w")]
    public Area ShearArea => Height * WebThickness;
}

/// <summary>
/// Square or rectangular hollow section.
/// A square tube is the B = H case.
/// </summary>
public record class BoxSection : ICrossSection
{
    [Symbol("A")]
    public Area CrossSectionalArea { get; init; }
    [Symbol("S")]
    public Volume SectionModulus { get; init; }
    [Symbol("I")]
    public AreaMomentOfInertia MomentOfInertia { get; init; }

    [Symbol("h")]
    public required Length Height { get; init; }

    [Symbol("t")]
    public required Length Thickness { get; init; }

    /// <summary>
    /// Both webs over their clear height between the flanges, 2·(H − 2t)·t. Clear rather than
    /// overall height, since the corners are shared with the flanges; the smaller area is the safe side.
    /// </summary>
    [Symbol("A_w"), Formula("2(h-2t)t")]
    public Area ShearArea => 2 * (Height - 2 * Thickness) * Thickness;

    /// <summary>
    /// A tube with sharp corners, <paramref name="width"/> wide and <paramref name="depth"/> deep, about the
    /// axis across its depth: A = BH − bh, I = (BH³ − bh³) / 12 and S = 2I / H, where b = B − 2t and
    /// h = H − 2t. A formed tube's rounded corners take a little off each, as a steel table prints them.
    /// </summary>
    public static BoxSection SharpCornered(Length width, Length depth, Length thickness)
    {
        var (b, h) = (width.Meters, depth.Meters);
        var (bi, hi) = (b - 2 * thickness.Meters, h - 2 * thickness.Meters);
        var i = (b * Pow(h, 3) - bi * Pow(hi, 3)) / 12;
        return new()
        {
            CrossSectionalArea = Area.FromSquareMeters(b * h - bi * hi),
            SectionModulus = Volume.FromCubicMeters(2 * i / h),
            MomentOfInertia = AreaMomentOfInertia.FromMetersToTheFourth(i),
            Height = depth,
            Thickness = thickness,
        };
    }
}

/// <summary>
/// A round tube (IfcCircleHollowProfileDef, <see cref="Diameter"/> twice its Radius and
/// <see cref="Thickness"/> its WallThickness).
/// </summary>
public record class CircularHollowSection : ICrossSection
{
    /// <summary>The outside diameter.</summary>
    [Symbol("D")]
    public required Length Diameter { get; init; }

    [Symbol("t")]
    public required Length Thickness { get; init; }

    Length InsideDiameter => Diameter - 2 * Thickness;

    /// <summary>π(D² − d²) / 4</summary>
    [Symbol("A"), Formula("π(D-t)t")]
    public Area CrossSectionalArea => PI / 4 * (Diameter * Diameter - InsideDiameter * InsideDiameter);

    /// <summary>2I / D</summary>
    [Symbol("S"), Formula("2I/D")]
    public Volume SectionModulus => Volume.FromCubicMeters(2 * MomentOfInertia.MetersToTheFourth / Diameter.Meters);

    /// <summary>π(D⁴ − d⁴) / 64</summary>
    [Symbol("I"), Formula("π(D^4-(D-2t)^4)/64")]
    public AreaMomentOfInertia MomentOfInertia => AreaMomentOfInertia.FromMetersToTheFourth(
        PI / 64 * (Pow(Diameter.Meters, 4) - Pow(InsideDiameter.Meters, 4)));

    /// <summary>√(I / A), the same about every axis.</summary>
    [Symbol("r"), Formula("√(I/A)")]
    public Length RadiusOfGyration =>
        Length.FromMeters(Sqrt(MomentOfInertia.MetersToTheFourth / CrossSectionalArea.SquareMeters));

    /// <summary>Half the tube, since the shear stress in a thin one peaks at twice its average.</summary>
    [Symbol("A_v"), Formula("A/2")]
    public Area ShearArea => CrossSectionalArea / 2;
}
