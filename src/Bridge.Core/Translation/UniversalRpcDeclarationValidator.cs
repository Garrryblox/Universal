namespace Bridge.Core.Translation;

/// <summary>Validates neutral RPC message-shape metadata without transmitting it.</summary>
public sealed class UniversalRpcDeclarationValidator
{
    public IReadOnlyList<string> Validate(UniversalRpcDeclaration? declaration)
    {
        var errors = new List<string>();
        if (declaration is null)
        {
            errors.Add("RPC declaration is required.");
            return errors;
        }

        if (string.IsNullOrWhiteSpace(declaration.RpcId))
            errors.Add("RPC ID is required.");
        if (string.IsNullOrWhiteSpace(declaration.Name))
            errors.Add("RPC name is required.");
        if (!Enum.IsDefined(declaration.Direction))
            errors.Add("RPC direction is invalid.");

        if (declaration.PayloadSchema is null)
        {
            errors.Add("RPC payload schema is required.");
        }
        else
        {
            foreach (var field in declaration.PayloadSchema)
            {
                if (string.IsNullOrWhiteSpace(field.Key))
                    errors.Add("RPC payload field name is required.");
                if (string.IsNullOrWhiteSpace(field.Value))
                    errors.Add($"RPC payload field '{field.Key}' type is required.");
            }
        }

        if (declaration.RequiredFields is null)
        {
            errors.Add("RPC required-fields list is required.");
        }
        else
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in declaration.RequiredFields)
            {
                if (string.IsNullOrWhiteSpace(field))
                {
                    errors.Add("RPC required field name cannot be empty.");
                    continue;
                }
                if (!seen.Add(field))
                    errors.Add($"Duplicate RPC required field '{field}'.");
                if (declaration.PayloadSchema is not null &&
                    !declaration.PayloadSchema.ContainsKey(field))
                    errors.Add($"Required RPC field '{field}' is absent from the payload schema.");
            }
        }

        return errors;
    }
}
