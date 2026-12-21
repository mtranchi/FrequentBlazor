using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using System.Text.RegularExpressions;

namespace FrequentBlazor.Client.FormComponents;

/// <summary>
/// Reflects over a model type exactly once and caches the result. This is the only place in
/// the AutoForm library that does real reflection work — <see cref="AutoForm"/> and
/// the field components never touch <see cref="PropertyInfo"/> themselves, they just read the
/// cached <see cref="FormFieldMetadata"/> list and call its compiled Getter/Setter delegates.
/// </summary>
public static partial class FormMetadataCache
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<FormFieldMetadata>> cache_ = new();

    /// <summary>
    /// The fields <see cref="AutoForm"/> should render for <paramref name="modelType"/>,
    /// in declaration order. Computed once per type and cached for the lifetime of the app.
    /// </summary>
    public static IReadOnlyList<FormFieldMetadata> GetFields(Type modelType) =>
        cache_.GetOrAdd(modelType, BuildFields);

    private static IReadOnlyList<FormFieldMetadata> BuildFields(Type modelType)
    {
        var fields = new List<FormFieldMetadata>();

        foreach (var property in modelType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanRead || !property.CanWrite) continue;
            if (property.GetCustomAttribute<FormIgnoreAttribute>() is not null) continue;
            if (property.GetCustomAttribute<NotMappedAttribute>() is not null) continue;
            if (!IsSupportedScalarType(property.PropertyType)) continue;

            fields.Add(BuildFieldMetadata(property));
        }

        return fields;
    }

    private static FormFieldMetadata BuildFieldMetadata(PropertyInfo property)
    {
        var isPhone = property.GetCustomAttribute<PhoneAttribute>() is not null;
        var isRichText = property.GetCustomAttribute<RichTextAttribute>() is not null;
        var isMultiline = property.GetCustomAttribute<DataTypeAttribute>()?.DataType == DataType.MultilineText;
        var inputKind = ResolveInputKind(property.PropertyType, property.GetCustomAttribute<MaxLengthAttribute>(), isPhone, isRichText, isMultiline);

        return new FormFieldMetadata
        {
            Property = property,
            PropertyName = property.Name,
            DisplayName = property.GetCustomAttribute<DisplayAttribute>()?.Name ?? SplitPascalCase(property.Name),
            ValueType = property.PropertyType,
            InputKind = inputKind,
            IsRequired = property.GetCustomAttribute<RequiredAttribute>() is not null,
            MaxLength = property.GetCustomAttribute<MaxLengthAttribute>()?.Length,
            Getter = PropertyAccessor.BuildGetter(property),
            Setter = PropertyAccessor.BuildSetter(property)
        };
    }

    // Only these scalar shapes are supported today — anything else (a Guid foreign key, a
    // navigation property, a collection) is silently skipped rather than guessed at. Picking a
    // related record needs a dedicated "select source" feature, deliberately deferred rather
    // than bolted on here.
    private static bool IsSupportedScalarType(Type type)
    {
        var underlyingType = Nullable.GetUnderlyingType(type) ?? type;

        return underlyingType.IsEnum
            || underlyingType == typeof(string)
            || underlyingType == typeof(bool)
            || underlyingType == typeof(DateOnly)
            || underlyingType == typeof(DateTime)
            || IsNumeric(underlyingType);
    }

    private static bool IsNumeric(Type type) =>
        type == typeof(int) || type == typeof(decimal) || type == typeof(double)
            || type == typeof(float) || type == typeof(long) || type == typeof(short) || type == typeof(byte);

    private static InputKind ResolveInputKind(Type propertyType, MaxLengthAttribute maxLength, bool isPhone, bool isRichText, bool isMultiline)
    {
        var underlyingType = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

        if (underlyingType.IsEnum) return InputKind.EnumSelect;
        if (underlyingType == typeof(bool)) return InputKind.Checkbox;
        if (underlyingType == typeof(DateOnly) || underlyingType == typeof(DateTime)) return InputKind.Date;
        if (IsNumeric(underlyingType)) return InputKind.Number;

        // Only string reaches here — see IsSupportedScalarType.
        if (isRichText) return InputKind.RichText;
        if (isPhone) return InputKind.Phone;
        // [DataType(DataType.MultilineText)] asks for a text area whatever the length; a long [MaxLength] gets one too.
        return isMultiline || maxLength is { Length: > 256 } ? InputKind.TextArea : InputKind.Text;
    }

    private static string SplitPascalCase(string propertyName) =>
        PascalCaseBoundary().Replace(propertyName, " $1");

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex PascalCaseBoundary();
}
