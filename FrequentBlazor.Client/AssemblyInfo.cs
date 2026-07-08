using System.Runtime.CompilerServices;

// PropertyAccessor/FieldAccessibility are internal — they're implementation details, not part
// of this library's public surface — but the test project needs direct access to verify them.
[assembly: InternalsVisibleTo("FrequentBlazor.Client.Tests")]
