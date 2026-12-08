namespace EngineeringFort;

/// <summary>
///     ACI 347R-14 Guide to Formwork for Concrete
/// </summary>
/// <remarks>
///     <see href="https://www.concrete.org/Portals/0/Files/PDF/CEU-347R-14.pdf">
///         ACI 347R-14: Guide to Formwork for Concrete
///     </see>
/// </remarks>
public static class Aci347
{
    /// <summary>
    ///     50 lb/ft² (2.4 kPa): minimum live load of workers, runways, screeds, and equipment on the horizontal
    ///     projection of formwork
    /// </summary>
    public static readonly Pressure MinimumLiveLoad = Pressure.FromPoundsForcePerSquareFoot(50);

    /// <summary>
    ///     75 lb/ft² (3.6 kPa): minimum live load where motorized carts are used
    /// </summary>
    public static readonly Pressure MinimumLiveLoadWithMotorizedCarts = Pressure.FromPoundsForcePerSquareFoot(75);

    /// <summary>
    ///     100 lb/ft² (4.8 kPa): minimum unfactored design load for combined dead and live loads
    /// </summary>
    public static readonly Pressure MinimumCombinedLoad = Pressure.FromPoundsForcePerSquareFoot(100);

    /// <summary>
    ///     125 lb/ft² (6.0 kPa): minimum unfactored design load for combined dead and live loads where motorized
    ///     carts are used
    /// </summary>
    public static readonly Pressure MinimumCombinedLoadWithMotorizedCarts =
        Pressure.FromPoundsForcePerSquareFoot(125);
}
