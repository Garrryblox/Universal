namespace Bridge.Core.Translation;

/// <summary>Validates neutral UI metadata without rendering or executing it.</summary>
public sealed class UniversalUiDeclarationValidator
{
    public IReadOnlyList<string> Validate(UniversalUiDeclaration? declaration)
    {
        var errors = new List<string>();
        if (declaration is null)
        {
            errors.Add("UI declaration is required.");
            return errors;
        }

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        ValidateNode(declaration, errors, seenIds, depth: 0);
        return errors;
    }

    private static void ValidateNode(
        UniversalUiDeclaration node,
        List<string> errors,
        HashSet<string> seenIds,
        int depth)
    {
        if (depth > 64)
        {
            errors.Add("UI declaration nesting exceeds the 64-level limit.");
            return;
        }

        if (string.IsNullOrWhiteSpace(node.ElementId))
            errors.Add("Element ID is required.");
        else if (!seenIds.Add(node.ElementId))
            errors.Add($"Duplicate element ID '{node.ElementId}'.");

        if (!Enum.IsDefined(node.ElementType))
            errors.Add($"Element '{node.ElementId}' has an unknown element type.");

        if (string.IsNullOrWhiteSpace(node.Label))
            errors.Add($"Element '{node.ElementId}' label is required.");

        if (node.Properties is null)
            errors.Add($"Element '{node.ElementId}' properties are required.");
        else
        {
            foreach (var property in node.Properties)
            {
                if (string.IsNullOrWhiteSpace(property.Key))
                    errors.Add($"Element '{node.ElementId}' has an empty property key.");
                if (property.Value is null)
                    errors.Add($"Element '{node.ElementId}' property '{property.Key}' has a null value.");
            }
        }

        if (node.Children is null)
            return;

        foreach (var child in node.Children)
        {
            if (child is null)
            {
                errors.Add($"Element '{node.ElementId}' contains a null child.");
                continue;
            }

            ValidateNode(child, errors, seenIds, depth + 1);
        }
    }
}
