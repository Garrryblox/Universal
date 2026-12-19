using System.Text.Json;
using Bridge.Core.AutoFix;
using Bridge.Core.Translation;

if (args.Length == 0)
{
    ShowHelp();
    return;
}

switch (args[0].ToLowerInvariant())
{
    case "analyze-api":
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: analyze-api <mod.dll> [report.json]");
            return;
        }

        try
        {
            var analyzer = new GameApiAnalyzer();
            var result = analyzer.Analyze(args[1]);

            Console.WriteLine($"Assembly: {result.AssemblyName}");
            Console.WriteLine($"API references: {result.References.Count}");

            foreach (var reference in result.References)
                Console.WriteLine($"- {reference.TypeName}.{reference.MemberName}");

            if (args.Length >= 3)
            {
                string json = JsonSerializer.Serialize(result,
                    new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(args[2], json);
                Console.WriteLine($"Report saved: {args[2]}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
        break;

    case "build-universal":
        if (args.Length < 3)
        {
            Console.WriteLine("Usage: build-universal <source-mod.zip> <output.uamp>");
            return;
        }

        try
        {
            var packageBuilder = new Bridge.Core.UniversalFormat.UniversalPackageBuilder();
            await packageBuilder.BuildFromZipAsync(args[1], args[2]);
            Console.WriteLine($"Universal package created: {args[2]}");
            Console.WriteLine("Status: wrapped, not converted; original mod files are preserved.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Universal package creation failed: {ex.Message}");
        }
        break;

    case "analyze-universal":
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: analyze-universal <package.uamp> [report.json]");
            return;
        }

        try
        {
            var compatibilityAnalyzer =
                new Bridge.Core.UniversalFormat.UniversalPackageCompatibilityAnalyzer(
                    Bridge.Core.UniversalFormat.UniversalPackageCompatibilityAnalyzer.CreateDescriptorRegistry());
            var compatibility = await compatibilityAnalyzer.AnalyzeAsync(args[1]);

            if (!compatibility.PackageValid)
            {
                Console.WriteLine("Universal package: INVALID");
                foreach (var error in compatibility.ValidationErrors)
                    Console.WriteLine($"- {error}");
                return;
            }

            Console.WriteLine($"Compatibility report: {compatibility.PackageFileName}");
            foreach (var note in compatibility.AnalysisNotes ?? Array.Empty<string>())
                Console.WriteLine($"Note: {note}");

            foreach (var assembly in compatibility.AssemblyInspections ?? Array.Empty<ModAssemblyInspection>())
            {
                Console.WriteLine($"Assembly: {assembly.FilePath}");
                Console.WriteLine($"  Managed .NET: {assembly.IsManagedAssembly}");
                if (!string.IsNullOrWhiteSpace(assembly.AssemblyName))
                    Console.WriteLine($"  Name: {assembly.AssemblyName}");
                if (assembly.TechnologyHints.Count > 0)
                    Console.WriteLine($"  Evidence: {string.Join(", ", assembly.TechnologyHints)}");
                if (!string.IsNullOrWhiteSpace(assembly.InspectionNote))
                    Console.WriteLine($"  Note: {assembly.InspectionNote}");
            }

            Console.WriteLine("Adapter implementation status:");
            foreach (var result in compatibility.Results)
            {
                Console.WriteLine($"  {result.FeatureType} / {result.Target}: {result.Status} " +
                    $"- executable={result.ProducesExecutableCode} - {result.Explanation}");
            }

            Console.WriteLine("Capability profile assessment (provisional, not proof of runtime compatibility):");
            foreach (var assessment in compatibility.ProfileAssessments ?? Array.Empty<Bridge.Core.UniversalFormat.PlatformProfileAssessment>())
            {
                Console.WriteLine($"  {assessment.FeatureType} / {assessment.Target}: " +
                    $"{(assessment.MarkedSupported ? "PROFILE MARKS SUPPORTED" : "PROFILE MARKS UNSUPPORTED")}");
                Console.WriteLine($"    Evidence: {assessment.Evidence}");
            }

            if (args.Length >= 3)
            {
                var json = Bridge.Core.UniversalFormat.UniversalPackageCompatibilityReportSerializer
                    .Serialize(compatibility);
                await File.WriteAllTextAsync(args[2], json);
                Console.WriteLine($"Compatibility report saved: {args[2]}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Universal package analysis failed: {ex.Message}");
        }
        break;

    case "validate-universal":
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: validate-universal <package.uamp> [--json]");
            Environment.ExitCode = 64;
            return;
        }

        try
        {
            var validator = new Bridge.Core.UniversalFormat.UniversalPackageValidator();
            var errors = await validator.ValidateAsync(args[1]);
            var machineReadable = args.Skip(2).Any(option =>
                option.Equals("--json", StringComparison.OrdinalIgnoreCase));

            if (machineReadable)
            {
                var result = new
                {
                    valid = errors.Count == 0,
                    errorCount = errors.Count,
                    errors = errors.Select(error => new
                    {
                        category = CategorizeValidationError(error),
                        message = error
                    })
                };
                Console.WriteLine(JsonSerializer.Serialize(result,
                    new JsonSerializerOptions { WriteIndented = true }));
            }
            else if (errors.Count == 0)
            {
                Console.WriteLine("Universal package: VALID");
            }
            else
            {
                Console.WriteLine("Universal package: INVALID");
                foreach (var error in errors)
                    Console.WriteLine($"- [{CategorizeValidationError(error)}] {error}");
            }

            Environment.ExitCode = errors.Count == 0 ? 0 : 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Package validation failed: {ex.Message}");
            Environment.ExitCode = 3;
        }
        break;

    case "validate-role":
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: validate-role <role.json> [--json]");
            Environment.ExitCode = 64;
            return;
        }

        try
        {
            var roleJson = await File.ReadAllTextAsync(args[1]);
            var role = JsonSerializer.Deserialize<UniversalRoleDeclaration>(roleJson);
            var roleErrors = new UniversalRoleDeclarationValidator().Validate(role);
            var roleMachineReadable = args.Skip(2).Any(option =>
                option.Equals("--json", StringComparison.OrdinalIgnoreCase));

            if (roleMachineReadable)
            {
                var result = new
                {
                    valid = roleErrors.Count == 0,
                    errorCount = roleErrors.Count,
                    errors = roleErrors
                };
                Console.WriteLine(JsonSerializer.Serialize(result,
                    new JsonSerializerOptions { WriteIndented = true }));
            }
            else if (roleErrors.Count == 0)
            {
                Console.WriteLine("Role declaration: VALID");
            }
            else
            {
                Console.WriteLine("Role declaration: INVALID");
                foreach (var error in roleErrors)
                    Console.WriteLine($"- {error}");
            }

            Environment.ExitCode = roleErrors.Count == 0 ? 0 : 2;
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"Role JSON is invalid: {ex.Message}");
            Environment.ExitCode = 2;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Role declaration could not be read: {ex.Message}");
            Environment.ExitCode = 3;
        }
        break;

    case "inspect-package":
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: inspect-package <mod.zip> [report.json]");
            return;
        }

        try
        {
            var importer = new ModImporter();
            var package = importer.InspectZip(args[1]);

            Console.WriteLine($"Package: {package.FileName}");
            Console.WriteLine($"Format: {package.PackageFormat}");
            Console.WriteLine($"Files: {package.Files.Count}");
            Console.WriteLine("Detected content:");

            foreach (var type in package.DetectedTypes)
                Console.WriteLine($"- {type}");

            Console.WriteLine("Package entries:");
            foreach (var file in package.Files)
                Console.WriteLine($"  {file}");

            if (args.Length >= 3)
            {
                var json = JsonSerializer.Serialize(package,
                    new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(args[2], json);
                Console.WriteLine($"Inspection report saved: {args[2]}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Package inspection failed: {ex.Message}");
        }
        break;

    case "analyze-features":
        if (args.Length < 3)
        {
            Console.WriteLine("Usage: analyze-features <platform> <feature1,feature2> [report.json]");
            return;
        }

        if (!Enum.TryParse<TargetPlatform>(args[1], true, out var target))
        {
            Console.WriteLine("Invalid platform. Use PC, Android, or iOS.");
            return;
        }

        var registry = DefaultPlatformProfiles.Create();
        var featureAnalyzer = new FeatureSupportAnalyzer(registry);
        var batchAnalyzer = new BatchFeatureAnalyzer(featureAnalyzer);
        var features = args[2].Split(',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var reports = batchAnalyzer.Analyze(features, target);

        foreach (var report in reports)
        {
            Console.WriteLine($"{report.FeatureName}: " +
                $"{(report.Supported ? "PROFILE MARKS SUPPORTED" : "PROFILE MARKS UNSUPPORTED")} - " +
                report.Explanation);
        }

        if (args.Length >= 4)
        {
            var exporter = new FeatureReportExporter();
            await exporter.ExportAsync(reports, args[3]);
            Console.WriteLine($"Report saved: {args[3]}");
        }
        break;

    case "convert-feature":
        if (args.Length < 3)
        {
            Console.WriteLine("Usage: convert-feature <feature-name> <output.json>");
            return;
        }

        var pipeline = new UniversalFeaturePipeline();
        await pipeline.ConvertAsync(args[1], args[2]);
        Console.WriteLine($"Universal feature saved to: {args[2]}");
        break;

    case "plan-feature":
        if (args.Length < 3)
        {
            Console.WriteLine("Usage: plan-feature <feature-name> <platform> [plan.json]");
            return;
        }

        if (!Enum.TryParse<TargetPlatform>(args[2], true, out var planTarget))
        {
            Console.WriteLine("Invalid platform. Use PC, Android, or iOS.");
            return;
        }

        var planMapper = new UniversalFeatureMapper();
        var universalFeature = planMapper.Map(args[1]);
        var planRegistry = DefaultPlatformProfiles.Create();
        var planner = new PlatformFeaturePlanner(planRegistry);
        var featurePlan = planner.CreatePlan(universalFeature, planTarget);

        Console.WriteLine($"{featurePlan.FeatureName}: " +
            $"{(featurePlan.CanTranslate ? "READY" : "BLOCKED")}");
        Console.WriteLine(featurePlan.Reason);

        if (args.Length >= 4)
        {
            var json = JsonSerializer.Serialize(featurePlan,
                new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(args[3], json);
            Console.WriteLine($"Plan saved: {args[3]}");
        }
        break;

    case "translate":
        if (args.Length < 4)
        {
            Console.WriteLine("Usage: translate <feature> <platform> <output.json>");
            return;
        }

        try
        {
            var mapper = new UniversalFeatureMapper();
            var feature = mapper.Map(args[1]);
            var engine = PlatformTranslatorFactory.Create();
            var translated = engine.Translate(feature, "Universal", args[2]);
            var json = JsonSerializer.Serialize(translated,
                new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(args[3], json);
            Console.WriteLine($"Translation descriptor saved: {args[3]}");
            Console.WriteLine("Note: this is a descriptor, not a converted executable mod.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Translation failed: {ex.Message}");
        }
        break;

    default:
        ShowHelp();
        break;
}

static string CategorizeValidationError(string error)
{
    if (error.Contains("not found", StringComparison.OrdinalIgnoreCase))
        return "FILE_NOT_FOUND";
    if (error.Contains("ZIP", StringComparison.OrdinalIgnoreCase))
        return "INVALID_ARCHIVE";
    if (error.Contains("manifest", StringComparison.OrdinalIgnoreCase) ||
        error.Contains("format version", StringComparison.OrdinalIgnoreCase) ||
        error.Contains("Package ID", StringComparison.OrdinalIgnoreCase) ||
        error.Contains("Original file name", StringComparison.OrdinalIgnoreCase))
        return "INVALID_MANIFEST";
    if (error.Contains("SHA-256", StringComparison.OrdinalIgnoreCase))
        return "HASH_MISMATCH";
    if (error.Contains("duplicate", StringComparison.OrdinalIgnoreCase))
        return "DUPLICATE_PATH";
    if (error.Contains("limit", StringComparison.OrdinalIgnoreCase) ||
        error.Contains("exceeds", StringComparison.OrdinalIgnoreCase))
        return "SIZE_LIMIT";
    return "VALIDATION_ERROR";
}

static void ShowHelp()
{
    Console.WriteLine("Among Us Universal Bridge");
    Console.WriteLine();
    Console.WriteLine("Commands:");
    Console.WriteLine("  analyze-api <mod.dll> [report.json]");
    Console.WriteLine("  inspect-package <mod.zip> [report.json]");
    Console.WriteLine("  validate-role <role.json> [--json] (exit 0 valid, 2 invalid, 3 error)");
    Console.WriteLine("  validate-universal <package.uamp> [--json] (exit 0 valid, 2 invalid, 3 error)");
    Console.WriteLine("  analyze-universal <package.uamp> [report.json]");
    Console.WriteLine("  build-universal <source-mod.zip> <output.uamp>");
    Console.WriteLine("  analyze-features <platform> <feature1,feature2> [report.json]");
    Console.WriteLine("  convert-feature <feature-name> <output.json>");
    Console.WriteLine("  plan-feature <feature-name> <platform> [plan.json]");
    Console.WriteLine("  translate <feature> <platform> <output.json>");
}
