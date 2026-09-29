using System.Linq.Expressions;
using FrequentBlazor.Client.FormComponents;

namespace FrequentBlazor.Client.Tests;

public class PropertyAccessorTests
{
    private class TestModel
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public void BuildGetter_ReadsCurrentValue()
    {
        var model = new TestModel { Name = "Room 4" };
        var property = typeof(TestModel).GetProperty(nameof(TestModel.Name))!;

        var getter = PropertyAccessor.BuildGetter(property);

        Assert.Equal("Room 4", getter(model));
    }

    [Fact]
    public void BuildSetter_WritesValueOntoInstance()
    {
        var model = new TestModel();
        var property = typeof(TestModel).GetProperty(nameof(TestModel.Name))!;

        var setter = PropertyAccessor.BuildSetter(property);
        setter(model, "Room 7");

        Assert.Equal("Room 7", model.Name);
    }

    // This is the exact property that mattered for a real bug: Blazor's FieldIdentifier.Create
    // rejects any ValueExpression that isn't a plain member access, and a naive expression
    // wrapping the compiled getter delegate (a method call) fails that check. Asserting the
    // Body's node type directly guards against that regression coming back.
    [Fact]
    public void BuildValueExpression_ProducesPlainMemberAccess_NotAMethodCallOrCast()
    {
        var model = new TestModel { Name = "Room 4" };
        var property = typeof(TestModel).GetProperty(nameof(TestModel.Name))!;

        var expression = PropertyAccessor.BuildValueExpression<string>(property, model);

        Assert.Equal(ExpressionType.MemberAccess, expression.Body.NodeType);
        Assert.Equal("Room 4", expression.Compile()());
    }
}
