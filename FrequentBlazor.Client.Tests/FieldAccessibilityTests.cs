using System.Linq.Expressions;
using Microsoft.AspNetCore.Components.Forms;
using FrequentBlazor.Client.FormComponents.Fields;

namespace FrequentBlazor.Client.Tests;

public class FieldAccessibilityTests
{
    private class TestModel
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public void GenerateId_UsesPropertyNameWhenExpressionIsAMemberAccess()
    {
        var model = new TestModel();
        Expression<Func<string>> valueExpression = () => model.Name;

        var id = FieldAccessibility.GenerateId(valueExpression, Guid.Empty);

        Assert.StartsWith("Name-", id);
    }

    [Fact]
    public void BuildInputAttributes_SetsAriaRequiredOnlyWhenRequired()
    {
        var required = FieldAccessibility.BuildInputAttributes(new Dictionary<string, object>(), "id1", "id1-validation", isRequired: true, isInvalid: false, "form-control");
        var optional = FieldAccessibility.BuildInputAttributes(new Dictionary<string, object>(), "id2", "id2-validation", isRequired: false, isInvalid: false, "form-control");

        Assert.Equal("true", required["aria-required"]);
        Assert.False(optional.ContainsKey("aria-required"));
    }

    [Fact]
    public void BuildInputAttributes_AppliesBaseClassWhenNoConsumerClassSupplied()
    {
        var result = FieldAccessibility.BuildInputAttributes(new Dictionary<string, object>(), "id1", "id1-validation", isRequired: false, isInvalid: false, "form-control");

        Assert.Equal("form-control", result["class"]);
    }

    [Fact]
    public void BuildInputAttributes_MergesBaseClassWithConsumerSuppliedClass()
    {
        var existing = new Dictionary<string, object> { ["class"] = "my-input" };

        var result = FieldAccessibility.BuildInputAttributes(existing, "id1", "id1-validation", isRequired: false, isInvalid: false, "form-control");

        Assert.Equal("form-control my-input", result["class"]);
    }

    [Fact]
    public void IsInvalid_FalseWhenEditContextIsNull()
    {
        var fieldIdentifier = FieldIdentifier.Create(() => new TestModel().Name);

        Assert.False(FieldAccessibility.IsInvalid(null!, fieldIdentifier));
    }
}
