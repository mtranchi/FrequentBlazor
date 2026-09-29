using System.Linq.Expressions;
using System.Reflection;

namespace FrequentBlazor.Client.FormComponents;

/// <summary>
/// Builds compiled getter/setter delegates for a property via expression trees, instead of
/// calling <see cref="PropertyInfo.GetValue(object?)"/>/<see cref="PropertyInfo.SetValue(object?, object?)"/>
/// directly. Reflection is only used here, once per property, to build the delegate — every
/// subsequent read/write is a normal compiled delegate call, which is what keeps rendering a
/// form fast even though the form itself is built generically.
/// </summary>
internal static class PropertyAccessor
{
    /// <summary>
    /// Builds a delegate equivalent to <c>instance =&gt; (object)((TDeclaring)instance).Property</c>.
    /// </summary>
    public static Func<object, object> BuildGetter(PropertyInfo property)
    {
        var instanceParameter = Expression.Parameter(typeof(object), "instance");
        var typedInstance = Expression.Convert(instanceParameter, property.DeclaringType!);
        var propertyAccess = Expression.Property(typedInstance, property);
        var boxedValue = Expression.Convert(propertyAccess, typeof(object));

        return Expression.Lambda<Func<object, object>>(boxedValue, instanceParameter).Compile();
    }

    /// <summary>
    /// Builds a delegate equivalent to <c>(instance, value) =&gt; ((TDeclaring)instance).Property = (TProperty)value</c>.
    /// </summary>
    public static Action<object, object> BuildSetter(PropertyInfo property)
    {
        var instanceParameter = Expression.Parameter(typeof(object), "instance");
        var valueParameter = Expression.Parameter(typeof(object), "value");
        var typedInstance = Expression.Convert(instanceParameter, property.DeclaringType!);
        var typedValue = Expression.Convert(valueParameter, property.PropertyType);
        var propertyAccess = Expression.Property(typedInstance, property);
        var assign = Expression.Assign(propertyAccess, typedValue);

        return Expression.Lambda<Action<object, object>>(assign, instanceParameter, valueParameter).Compile();
    }

    /// <summary>
    /// Builds a genuine <c>() =&gt; model.Property</c> expression tree — not compiled, and not
    /// built from <see cref="BuildGetter"/>'s delegate. This is specifically for a custom
    /// *Input component's <c>ValueExpression</c>: Blazor's <c>FieldIdentifier.Create</c> only accepts a
    /// simple member-access expression, and rejects anything containing a cast or method call
    /// (which is exactly what wrapping <see cref="BuildGetter"/>'s delegate in a lambda would
    /// produce).
    /// </summary>
    public static Expression<Func<TValue>> BuildValueExpression<TValue>(PropertyInfo property, object model)
    {
        var instance = Expression.Constant(model, model.GetType());
        var propertyAccess = Expression.Property(instance, property);

        return Expression.Lambda<Func<TValue>>(propertyAccess);
    }
}
