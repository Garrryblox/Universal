namespace Bridge.Core.Translation;

/// <summary>Validates neutral role metadata; no game-side behavior is executed.</summary>
public sealed class UniversalRoleDeclarationValidator
{
    public IReadOnlyList<string> Validate(UniversalRoleDeclaration? declaration)
    {
        var errors = new List<string>();
        if (declaration is null)
        {
            errors.Add("Role declaration is required.");
            return errors;
        }

        if (string.IsNullOrWhiteSpace(declaration.RoleId))
            errors.Add("Role ID is required.");
        if (string.IsNullOrWhiteSpace(declaration.Name))
            errors.Add("Role name is required.");
        if (string.IsNullOrWhiteSpace(declaration.Description))
            errors.Add("Role description is required.");

        if (declaration.Properties is null)
        {
            errors.Add("Role properties are required.");
        }
        else
        {
            foreach (var property in declaration.Properties)
            {
                if (string.IsNullOrWhiteSpace(property.Key))
                    errors.Add("Role property key cannot be empty.");
                if (string.IsNullOrWhiteSpace(property.Value))
                    errors.Add($"Role property '{property.Key}' value cannot be empty.");
            }
        }

        if (declaration.AbilityIds is null)
        {
            errors.Add("Role ability IDs list is required.");
        }
        else
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var abilityId in declaration.AbilityIds)
            {
                if (string.IsNullOrWhiteSpace(abilityId))
                {
                    errors.Add("Role ability ID cannot be empty.");
                    continue;
                }
                if (!seen.Add(abilityId))
                    errors.Add($"Duplicate role ability ID '{abilityId}'.");
            }
        }

        return errors;
    }
}
