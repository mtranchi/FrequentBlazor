using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FrequentBlazor.Client.FormComponents;

namespace FrequentBlazor.Client.Tests;

public class FormMetadataCacheTests
{
    private class TestModel
    {
        [Required, MaxLength(50)]
        public string ShortText { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string LongText { get; set; } = string.Empty;

        [RichText, MaxLength(4000)]
        public string RichText { get; set; } = string.Empty;

        [DataType(DataType.MultilineText), MaxLength(256)]
        public string Note { get; set; } = string.Empty;

        public int Number { get; set; }

        // Not a supported scalar type — almost always a foreign key, deliberately skipped
        // rather than guessed at (see FormMetadataCache.IsSupportedScalarType).
        public Guid RelatedId { get; set; }

        [NotMapped]
        public string Computed { get; set; } = string.Empty;

        [FormIgnore]
        public string Hidden { get; set; } = string.Empty;
    }

    [Fact]
    public void GetFields_SkipsUnsupportedAndExcludedProperties()
    {
        var fields = FormMetadataCache.GetFields(typeof(TestModel));

        Assert.Equal(["ShortText", "LongText", "RichText", "Note", "Number"], fields.Select(f => f.PropertyName));
    }

    [Fact]
    public void GetFields_ReturnsSameCachedInstanceForSameType()
    {
        var first = FormMetadataCache.GetFields(typeof(TestModel));
        var second = FormMetadataCache.GetFields(typeof(TestModel));

        Assert.Same(first, second);
    }

    [Fact]
    public void GetFields_ShortStringResolvesToText_LongStringResolvesToTextArea()
    {
        var fields = FormMetadataCache.GetFields(typeof(TestModel));

        Assert.Equal(InputKind.Text, fields.Single(f => f.PropertyName == "ShortText").InputKind);
        Assert.Equal(InputKind.TextArea, fields.Single(f => f.PropertyName == "LongText").InputKind);
        // [RichText] wins over the long-string rule: a marked property gets the what-you-see editor, not a text area.
        Assert.Equal(InputKind.RichText, fields.Single(f => f.PropertyName == "RichText").InputKind);
        // [DataType(MultilineText)] gives a text area even when the string is short.
        Assert.Equal(InputKind.TextArea, fields.Single(f => f.PropertyName == "Note").InputKind);
    }

    [Fact]
    public void GetFields_RequiredAttributeIsReflectedOnMetadata()
    {
        var fields = FormMetadataCache.GetFields(typeof(TestModel));

        Assert.True(fields.Single(f => f.PropertyName == "ShortText").IsRequired);
        Assert.False(fields.Single(f => f.PropertyName == "LongText").IsRequired);
    }
}
