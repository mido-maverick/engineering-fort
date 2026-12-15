namespace EngineeringFort.Formwork;

/// <summary>
///     The vertical loads on formwork by kind, each a pressure on its horizontal projection: the dead load of the
///     formwork and the concrete, and the impact and live load on them
/// </summary>
/// <remarks>
///     Each member is named after its display string, so a form that labels members by their names shows them
///     translated.
/// </remarks>
/// <param name="FormworkSelfWeight">The weight of the formwork itself</param>
/// <param name="ConcreteLoad">The weight of the fresh concrete, without impact</param>
/// <param name="ImpactLoad">The impact of placing the concrete; zero where the live load allows for it</param>
/// <param name="LiveLoad">Workers, runways, screeds and equipment</param>
public sealed record class FormworkVerticalLoads(
    Pressure FormworkSelfWeight,
    Pressure ConcreteLoad,
    Pressure ImpactLoad,
    Pressure LiveLoad)
{
    /// <summary>
    ///     The formwork and the concrete, without impact
    /// </summary>
    public Pressure DeadLoad => FormworkSelfWeight + ConcreteLoad;

    /// <summary>
    ///     Every load
    /// </summary>
    public Pressure TotalLoad => DeadLoad + ImpactLoad + LiveLoad;
}
