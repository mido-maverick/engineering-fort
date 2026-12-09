namespace EngineeringFort;

public static class SteelConstructionManual
{
    /// <summary>
    /// The structural formation (configuration) of a beam, determining its support conditions.
    /// </summary>
    public enum BeamForm
    {
        /// <summary>
        /// Simply Supported
        /// </summary>
        [Display(Name = nameof(BeamFormulas.SimpleBeam), ResourceType = typeof(DisplayStrings))]
        Simple,

        [Display(Name = nameof(BeamFormulas.CantileverBeam), ResourceType = typeof(DisplayStrings))]
        Cantilever,

        [Display(Name = nameof(BeamFormulas.ContinuousBeam), ResourceType = typeof(DisplayStrings))]
        Continuous
    }

    public enum LoadingCondition
    {
        UniformlyDistributed,
        IncreasingUniformlyToOneEnd,
        IncreasingUniformlyToCenter
    }

    public static class BeamFormulas
    {
        /// <summary>
        /// Simply Supported Beam
        /// </summary>
        public static class SimpleBeam
        {
            public static class UniformlyDistributedLoad
            {
                /// <summary>
                /// (w * l) / 2
                /// </summary>
                /// <returns>The maximum shear force</returns>
                public static Force Vmax(ForcePerLength w, Length l) => (w * l) / 2;

                /// <summary>
                /// (w * (l * l)) / 8
                /// </summary>
                /// <returns>The maximum bending moment</returns>
                public static Torque Mmax(ForcePerLength w, Length l) => (w * (l * l)) / 8;

                /// <summary>
                /// (5 * w * (l * l * l * l)) / (384 * E * I)
                /// </summary>
                /// <returns>The maximum deflection</returns>
                public static Length Δmax(ForcePerLength w, Length l, Pressure E, AreaMomentOfInertia I)
                {
                    var eiNewtonSquareMeters = E.Pascals * I.MetersToTheFourth;
                    if (eiNewtonSquareMeters is 0) return Length.Zero;

                    return Length.FromMeters((5 * w.NewtonsPerMeter * Pow(l.Meters, 4)) / (384 * eiNewtonSquareMeters));
                }
            }
        }

        public static class CantileverBeam
        {
            public static class UniformlyDistributedLoad
            {
                /// <summary>
                /// w * l
                /// </summary>
                /// <returns>The maximum shear force</returns>
                public static Force Vmax(ForcePerLength w, Length l) => w * l;

                /// <summary>
                /// (w * (l * l)) / 2
                /// </summary>
                /// <returns>The maximum bending moment</returns>
                public static Torque Mmax(ForcePerLength w, Length l) => (w * (l * l)) / 2;

                /// <summary>
                /// (w * (l * l * l * l)) / (8 * E * I)
                /// </summary>
                /// <returns>The maximum deflection</returns>
                public static Length Δmax(ForcePerLength w, Length l, Pressure E, AreaMomentOfInertia I)
                {
                    var eiNewtonSquareMeters = E.Pascals * I.MetersToTheFourth;
                    if (eiNewtonSquareMeters is 0) return Length.Zero;

                    return Length.FromMeters((w.NewtonsPerMeter * Pow(l.Meters, 4)) / (8 * eiNewtonSquareMeters));
                }
            }
        }

        public static class ContinuousBeam
        {
            public static class ThreeEqualSpans
            {
                public static class AllSpansLoaded
                {
                    /// <summary>
                    /// 0.6 * (w * l)
                    /// </summary>
                    /// <returns>The maximum shear force</returns>
                    public static Force Vmax(ForcePerLength w, Length l) => 0.6 * (w * l);

                    /// <summary>
                    /// 0.1 * (w * (l * l))
                    /// </summary>
                    /// <returns>The maximum bending moment</returns>
                    public static Torque Mmax(ForcePerLength w, Length l) => 0.1 * (w * (l * l));

                    /// <summary>
                    /// (w * (l * l * l * l)) / (145 * E * I)
                    /// </summary>
                    /// <returns>The maximum deflection</returns>
                    public static Length Δmax(ForcePerLength w, Length l, Pressure E, AreaMomentOfInertia I)
                    {
                        var eiNewtonSquareMeters = E.Pascals * I.MetersToTheFourth;
                        if (eiNewtonSquareMeters is 0) return Length.Zero;

                        return Length.FromMeters((w.NewtonsPerMeter * Pow(l.Meters, 4)) / (145 * eiNewtonSquareMeters));
                    }
                }
            }
        }
    }

    public static class SteelSpecs
    {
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

        /// <param name="Material">The steel, which the elastic modulus and the allowable stresses come from</param>
        public record SteelBeam(ICrossSection CrossSection, ForcePerLength WeightPerLength, Steel Material);

        /// <summary>7.85 g/cm³, the density a steel table works masses out with</summary>
        public static readonly Density SteelDensity = Density.FromGramsPerCubicCentimeter(7.85);

        /// <summary>
        ///     A tube with <see cref="BoxSection.SharpCornered"/>, weighing its area at <see cref="SteelDensity"/>
        /// </summary>
        static SteelBeam SharpCorneredTube(Length width, Length depth, Length thickness, Steel material)
        {
            var section = BoxSection.SharpCornered(width, depth, thickness);
            // A kilogram of mass weighs a kilogram-force.
            var weight = section.CrossSectionalArea.SquareMeters * SteelDensity.KilogramsPerCubicMeter;
            return new(section, ForcePerLength.FromKilogramsForcePerMeter(weight), material);
        }

        /// <summary>
        ///     Steel shapes with their section properties, self weights and steels
        /// </summary>
        /// <remarks>
        ///     □100×100×3.2 follows
        ///     <see href="https://www.ns-kenzai.co.jp/pdf/a1/a1_4.pdf">
        ///         日鉄建材: 一般構造用角形鋼管 STKR
        ///     </see>.
        ///     <para>
        ///         □100×100×2.0 and □75×125×2.0 are worked out with <see cref="BoxSection.SharpCornered"/> and
        ///         <see cref="SteelDensity"/>. □75×125 stands 125 mm deep, and its figures are about that axis.
        ///     </para>
        ///     <para>The figures of the H and C shapes cite no table.</para>
        /// </remarks>
        public static readonly Dictionary<string, SteelBeam> Presets = new()
        {
            {
                "H150×75×5×7",
                new SteelBeam(
                    new HSection()
                    {
                        CrossSectionalArea = Area.FromSquareCentimeters(17.85),
                        SectionModulus = Volume.FromCubicCentimeters(88.8),
                        MomentOfInertia = AreaMomentOfInertia.FromCentimetersToTheFourth(666),
                        Height = Length.FromMillimeters(150),
                        WebThickness = Length.FromMillimeters(5),
                    },
                    ForcePerLength.FromKilogramsForcePerMeter(14),
                    Steel.A36
                )
            },
            {
                "H200×100×5.5×8",
                new SteelBeam(
                    new HSection()
                    {
                        CrossSectionalArea = Area.FromSquareCentimeters(26.67),
                        SectionModulus = Volume.FromCubicCentimeters(181),
                        MomentOfInertia = AreaMomentOfInertia.FromCentimetersToTheFourth(1810),
                        Height = Length.FromMillimeters(200),
                        WebThickness = Length.FromMillimeters(5.5),
                    },
                    ForcePerLength.FromKilogramsForcePerMeter(20.9),
                    Steel.A36
                )
            },
            {
                "C100×50×5×7.5",
                new SteelBeam(
                    new CSection()
                    {
                        CrossSectionalArea = Area.FromSquareCentimeters(11.92),
                        SectionModulus = Volume.FromCubicCentimeters(37.6),
                        MomentOfInertia = AreaMomentOfInertia.FromCentimetersToTheFourth(188),
                        Height = Length.FromMillimeters(100),
                        WebThickness = Length.FromMillimeters(5),
                    },
                    ForcePerLength.FromKilogramsForcePerMeter(9.36),
                    Steel.A36
                )
            },
            {
                "□100×100×3.2",
                new SteelBeam(
                    new BoxSection()
                    {
                        CrossSectionalArea = Area.FromSquareCentimeters(12.13),
                        SectionModulus = Volume.FromCubicCentimeters(37.5),
                        MomentOfInertia = AreaMomentOfInertia.FromCentimetersToTheFourth(187),
                        Height = Length.FromMillimeters(100),
                        Thickness = Length.FromMillimeters(3.2),
                    },
                    ForcePerLength.FromKilogramsForcePerMeter(9.52),
                    Steel.STKR400
                )
            },
            {
                "□100×100×2.0",
                SharpCorneredTube(
                    Length.FromMillimeters(100), Length.FromMillimeters(100), Length.FromMillimeters(2),
                    Steel.鋼結構設計手冊)
            },
            {
                "□75×125×2.0",
                SharpCorneredTube(
                    Length.FromMillimeters(75), Length.FromMillimeters(125), Length.FromMillimeters(2),
                    Steel.鋼結構設計手冊)
            },
        };
    }
}
