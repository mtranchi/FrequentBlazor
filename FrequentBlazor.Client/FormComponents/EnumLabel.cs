using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.RegularExpressions;

namespace FrequentBlazor.Client.FormComponents;

/// <summary>
/// Human-readable text for an enum value: the member's <see cref="DisplayAttribute"/> name if it
/// has one, otherwise its identifier with a space at each lower-to-upper boundary
/// (<c>PropertyManager</c> becomes "Property Manager", <c>CashApp</c> becomes "Cash App"; an
/// all-caps name such as <c>ACH</c> is left alone). Used for every enum-driven option list and
/// anywhere an enum is shown to a person.
/// </summary>
public static class EnumLabel
{
    private static readonly Regex wordBoundary_ = new("(?<=[a-z0-9])(?=[A-Z])", RegexOptions.Compiled);

    public static string For(Enum value_)
    {
        var name = value_.ToString();
        var display = value_.GetType().GetField(name)?.GetCustomAttribute<DisplayAttribute>()?.Name;
        return display ?? wordBoundary_.Replace(name, " ");
    }
}
