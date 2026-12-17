namespace EngineeringFort;

/// <summary>
/// The symbol a member is written as in a calculation, in a subset of LaTeX: one character after
/// <c>_</c> is a subscript, as in <c>f_b</c>, and braces take more, as in <c>F_{cr}</c>. Greek
/// letters are written as themselves, <c>δ_a</c> rather than <c>\delta_a</c>, as unicode-math
/// reads them.
/// </summary>
/// <remarks>
/// Neither an interface's members nor a type's same-named members elsewhere lend it theirs, so
/// each declaration carries its own; an override takes its base's.
/// </remarks>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SymbolAttribute(string symbol) : Attribute
{
    public string Symbol { get; } = symbol;
}
