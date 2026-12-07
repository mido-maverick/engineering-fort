namespace EngineeringFort;

/// <remarks>
///     UnitsNet 5 lacks these operators; remove them on upgrading to UnitsNet 6, which adds them.
/// </remarks>
public static class PressureExtensions
{
    extension(Pressure)
    {
        /// <summary>
        ///     The line load of <paramref name="pressure" /> over <paramref name="width" />
        /// </summary>
        public static ForcePerLength operator *(Pressure pressure, Length width) =>
            ForcePerLength.FromNewtonsPerMeter(pressure.Pascals * width.Meters);

        /// <inheritdoc cref="PressureExtensions.extension(Pressure).operator *(Pressure, Length)" />
        public static ForcePerLength operator *(Length width, Pressure pressure) => pressure * width;
    }
}
