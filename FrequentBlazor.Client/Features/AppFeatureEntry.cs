namespace FrequentBlazor.Client.Features;

// One entry in a FeatureList — deliberately just icon+title+description, mirroring the shape
// DriversApp's Flutter app_features.dart already uses (see that app's CLAUDE.md standing rule:
// "keep the in-app Features page in sync with real functionality"). Each consuming app owns its
// own list of these as plain data (its own AppFeatures.cs or similar) — this package only owns
// the display component, the same split as AutoForm owning rendering while the model owns data.
public record AppFeatureEntry(string IconCssClass, string Title, string Description);
