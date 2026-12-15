namespace EngineeringFort.Formwork;

/// <summary>
///     The vertical loads on formwork by kind, each a pressure on its horizontal projection: the dead load of the
///     concrete and the formwork, and the impact and live load on them
/// </summary>
/// <remarks>
///     Each member is named after its display string, so a form that labels members by their names shows them
///     translated.
/// </remarks>
/// <param name="ConcreteLoad">The weight of the fresh concrete, without impact</param>
/// <param name="FormworkSelfWeight">The weight of the formwork itself</param>
/// <param name="ImpactLoad">The impact of placing the concrete; zero where the live load allows for it</param>
/// <param name="LiveLoad">Workers, runways, screeds and equipment</param>
public sealed record class FormworkVerticalLoads(
    Pressure ConcreteLoad,
    Pressure FormworkSelfWeight,
    Pressure ImpactLoad,
    Pressure LiveLoad)
{
    /// <summary>
    ///     The concrete and the formwork, without impact
    /// </summary>
    public Pressure DeadLoad => ConcreteLoad + FormworkSelfWeight;

    /// <summary>
    ///     Every load
    /// </summary>
    public Pressure TotalLoad => DeadLoad + ImpactLoad + LiveLoad;
}
