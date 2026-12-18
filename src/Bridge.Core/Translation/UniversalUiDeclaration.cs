namespace Bridge.Core.Translation;

/// <summary>
/// Serializable, platform-neutral description of a UI element.
/// This is metadata for adapters and preview tools, not a renderer.
/// </summary>
public sealed record UniversalUiDeclaration(
    string ElementId,
    UniversalUiElementType ElementType,
    string Label,
    IReadOnlyDictionary<string, string> Properties,
    IReadOnlyList<UniversalUiDeclaration>? Children = null);

public enum UniversalUiElementType
{
    Container,
    Text,
    Button,
    Toggle,
    Input,
    Image
}
