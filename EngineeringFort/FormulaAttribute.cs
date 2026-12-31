namespace EngineeringFort;

/// <summary>
/// How a member is worked out, without its left side and in <see cref="SymbolAttribute"/>'s subset of
/// LaTeX, with <c>^</c> for a superscript as <c>_</c> is for a subscript: <c>bh^2/6</c>.
/// </summary>
/// <remarks>
/// <para>
/// A fraction is written with <c>/</c>, a minus as the ASCII <c>-</c>, and a root as <c>√</c> before
/// parentheses. A space parts a script from the symbol after it, as in <c>F_a A</c>.
/// </para>
/// <para>
/// Only for a formula that holds for every instance, in symbols that members carry, but for
/// <c>A_v</c>: the shear area, whatever a section's own symbol for it. One that depends on an
/// instance, as a moment does on its beam's form, has none. An override takes its base's.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Property)]
public sealed class FormulaAttribute(string formula) : Attribute
{
    public string Formula { get; } = formula;
}
