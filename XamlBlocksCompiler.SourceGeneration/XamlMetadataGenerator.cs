using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace XamlBlocksCompiler.SourceGeneration;

[Generator]
public sealed class XamlMetadataGenerator : IIncrementalGenerator
{
    private const string AttributeName = "XamlBlocksCompiler.Syntax.XamlControlAttribute";
    private const string ContentSyntaxName = "XamlBlocksCompiler.Syntax.Controls.XamlContentSyntax";
    private const string GridLengthTypeName = "XamlBlocksCompiler.Syntax.Controls.GridLength";

    private static readonly HashSet<string> ExcludedProperties =
    [
        with(StringComparer.Ordinal),
        "Namespaces",
        "Attributes",
        "Name",
        "Children",
        "Parent"
    ];

    // ------------------------------------------------------------
    // Initialization
    // ------------------------------------------------------------

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var controls = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeName,
                static (node, _) => node is TypeDeclarationSyntax,
                static (ctx, _) => (INamedTypeSymbol)ctx.TargetSymbol)
            .Where(static type => IsSupportedControl(type));

        context.RegisterSourceOutput(
            controls,
            static (spc, type) =>
            {
                var properties = GetProperties(type)
                    .Where(IsReadableProperty)
                    .Where(static property => !ExcludedProperties.Contains(property.Name))
                    .ToArray();

                var builder = new StringBuilder();

                AppendMetadata(builder, type, properties, spc);

                spc.AddSource(GetHintName(type), SourceText.From(builder.ToString(), Encoding.UTF8));
            });

        context.RegisterSourceOutput(
            controls.Collect(),
            static (spc, types) =>
            {
                var builder = new StringBuilder();

                AppendRegistry(builder, types);

                spc.AddSource("XamlControlRegistry.g.cs", SourceText.From(builder.ToString(), Encoding.UTF8));
            });
    }

    // ------------------------------------------------------------
    // Control discovery
    // ------------------------------------------------------------

    private static bool IsSupportedControl(INamedTypeSymbol type)
    {
        return type.TypeKind == TypeKind.Class
            && !type.IsStatic
            && !type.IsAbstract
            && !type.IsGenericType
            && type.ContainingType is null
            && HasAccessibleParameterlessConstructor(type);
    }

    private static bool HasAccessibleParameterlessConstructor(INamedTypeSymbol type)
    {
        return type.InstanceConstructors.Any(static constructor =>
            constructor.Parameters.Length == 0 &&
            constructor.DeclaredAccessibility is
                Accessibility.Public or
                Accessibility.Internal or
                Accessibility.ProtectedOrInternal);
    }

    private static bool IsReadableProperty(IPropertySymbol property)
    {
        return !property.IsStatic
            && !property.IsIndexer
            && property.DeclaredAccessibility == Accessibility.Public
            && property.GetMethod?.DeclaredAccessibility == Accessibility.Public;
    }

    private static bool IsWritableProperty(IPropertySymbol property)
    {
        return property.SetMethod?.DeclaredAccessibility == Accessibility.Public;
    }

    private static string GetHintName(INamedTypeSymbol type)
    {
        string fullName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        string safeName = new(
        [
            .. fullName.Select(static c => char.IsLetterOrDigit(c) ? c : '_')
        ]);

        return $"{safeName}.XamlMetadata.g.cs";
    }

    private static string GetMetadataTypeName(INamedTypeSymbol type)
    {
        string ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString() + ".";

        return $"global::{ns}{type.Name}XamlMetadata";
    }

    private static string GetQualifiedTypeName(ITypeSymbol type)
    {
        return type.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
    }

    // ------------------------------------------------------------
    // Property discovery
    // ------------------------------------------------------------

    private static IEnumerable<IPropertySymbol> GetProperties(INamedTypeSymbol type)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var property in current.GetMembers().OfType<IPropertySymbol>())
            {
                if (seen.Add(property.Name))
                    yield return property;
            }
        }
    }

    // ------------------------------------------------------------
    // Type identification
    // ------------------------------------------------------------

    private static bool HasParseMethod(ITypeSymbol type)
    {
        return type.GetMembers("Parse")
            .OfType<IMethodSymbol>()
            .Any(method =>
                method.IsStatic &&
                method.DeclaredAccessibility == Accessibility.Public &&
                method.Parameters.Length == 1 &&
                method.Parameters[0].Type.SpecialType == SpecialType.System_String &&
                SymbolEqualityComparer.Default.Equals(method.ReturnType, type));
    }

    private static ITypeSymbol GetUnderlyingType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol
            {
                OriginalDefinition.SpecialType: SpecialType.System_Nullable_T
            } nullable)
        {
            return nullable.TypeArguments[0];
        }

        return type;
    }

    private static bool IsType(ITypeSymbol type, SpecialType specialType)
    {
        return GetUnderlyingType(type).SpecialType == specialType;
    }

    private static bool IsNamedType(ITypeSymbol type, string metadataName)
    {
        return GetQualifiedTypeName(type) == metadataName;
    }

    private static bool IsNumericType(ITypeSymbol type)
    {
        return GetUnderlyingType(type).SpecialType is
            SpecialType.System_Double or
            SpecialType.System_Single or
            SpecialType.System_Int32 or
            SpecialType.System_Int64 or
            SpecialType.System_Int16 or
            SpecialType.System_Byte or
            SpecialType.System_Decimal;
    }

    private static bool IsGridLengthList(IPropertySymbol property)
    {
        return property.Type is INamedTypeSymbol named
            && GetQualifiedTypeName(named.OriginalDefinition) == "System.Collections.Generic.List<T>"
            && named.TypeArguments.Length == 1
            && IsNamedType(named.TypeArguments[0], GridLengthTypeName);
    }

    private static bool IsAttachedProperty(string name)
    {
        return name.Contains("_") && !name.EndsWith("_") && !name.StartsWith("_");
    }

    // ------------------------------------------------------------
    // Serialization
    // ------------------------------------------------------------

    private static void AppendAttributeWriter(StringBuilder builder, IPropertySymbol property)
    {
        string propertyName = SymbolDisplay.FormatLiteral(property.Name, true);
        string identifier = EscapeIdentifier(property.Name);

        // Collections need their elements serialized individually.
        if (IsGridLengthList(property))
        {
            AppendCode(builder, 2, $$"""
                if (control.{{identifier}}.Count > 0)
                    writer.WriteAttributeString({{propertyName}}, string.Join(", ", control.{{identifier}}));
                """);

            return;
        }

        if (IsAttachedProperty(propertyName))
        {
            var name = propertyName.Split('_');
            if (name.Length < 2)
                throw new Exception("An attached property name cannot end with a '_'");

            AppendLine(builder, 2,
                $"writer.WriteAttributeString({name[0]}.{name[1]}, global::System.Convert.ToString(control.{identifier}, global::System.Globalization.CultureInfo.InvariantCulture));");

            return;
        }

        AppendLine(builder, 2,
            $"writer.WriteAttributeString({propertyName}, global::System.Convert.ToString(control.{identifier}, global::System.Globalization.CultureInfo.InvariantCulture));");
    }

    // ------------------------------------------------------------
    // Deserialization
    // ------------------------------------------------------------

    private static bool CanDeserializeProperty(IPropertySymbol property)
    {
        if (!IsWritableProperty(property))
            return false;

        return IsGridLengthList(property)
            || IsType(property.Type, SpecialType.System_String)
            || IsNumericType(property.Type)
            || IsType(property.Type, SpecialType.System_Boolean)
            || property.Type.TypeKind == TypeKind.Enum
            || HasParseMethod(property.Type);
    }

    private static bool AppendAttributeReader(StringBuilder builder, IPropertySymbol property)
    {
        string name = SymbolDisplay.FormatLiteral(property.Name, true);
        string identifier = EscapeIdentifier(property.Name);

        if (IsGridLengthList(property))
        {
            AppendCode(builder, 3, $$"""
                case {{name}}:
                {
                    control.{{identifier}}.Clear();

                    foreach (var rawPart in value.Split(',', global::System.StringSplitOptions.RemoveEmptyEntries))
                    {
                        var part = rawPart.Trim();

                        if (part.Length > 0)
                            control.{{identifier}}.Add(global::XamlBlocksCompiler.Syntax.Controls.GridLength.Parse(part));
                    }

                    return true;
                }
                """);

            return true;
        }

        string? assignment = null;

        if (IsAttachedProperty(name))
        {
            var attachedName = name.Split('_');
            if (attachedName.Length < 2)
                return false;

            string typeName = property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            assignment = $"control.{identifier} = {typeName}.Parse(value);";

            AppendCode(builder, 3, $$"""
                case {{attachedName[0]}}.{{attachedName[1]}}:
                {
                    {{assignment}}
                    return true;
                }
                """);

            return true;
        }

        if (IsType(property.Type, SpecialType.System_String))
        {
            assignment = $"control.{identifier} = value;";
        }
        else if (property.Type.TypeKind == TypeKind.Enum)
        {
            string typeName = property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            assignment = $"control.{identifier} = global::System.Enum.Parse<{typeName}>(value);";
        }
        else
        {
            var type = property.Type;

            var parseMethod = type.GetMembers("Parse")
                .OfType<IMethodSymbol>()
                .FirstOrDefault(method =>
                    method.IsStatic &&
                    method.DeclaredAccessibility == Accessibility.Public &&
                    method.Parameters.Length == 1 &&
                    method.Parameters[0].Type.SpecialType == SpecialType.System_String &&
                    SymbolEqualityComparer.Default.Equals(method.ReturnType, type));

            if (parseMethod is not null)
            {
                string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                assignment = $"control.{identifier} = {typeName}.Parse(value);";
            }
        }

        if (assignment is null)
            return false;

        AppendCode(builder, 3, $$"""
            case {{name}}:
            {
                {{assignment}}
                return true;
            }
            """);

        return true;
    }

    // ------------------------------------------------------------
    // Content controls
    // ------------------------------------------------------------

    private static bool IsContentControl(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.ToDisplayString() == ContentSyntaxName)
                return true;
        }

        return false;
    }

    private static IPropertySymbol? GetContentProperty(INamedTypeSymbol type)
    {
        return GetProperties(type).FirstOrDefault(static property => property.Name == "Content");
    }

    private static void AppendContentReader(StringBuilder builder, INamedTypeSymbol type, IPropertySymbol contentProperty)
    {
        string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        string propertyName = EscapeIdentifier(contentProperty.Name);

        AppendCode(builder, 1, $$"""
            public static bool ReadContent({{typeName}} control, object? content)
            {
                control.{{propertyName}} = content;
                return true;
            }
            """);
    }

    // ------------------------------------------------------------
    // Element names
    // ------------------------------------------------------------

    private static string GetElementName(INamedTypeSymbol type)
    {
        var attribute = type.GetAttributes()
            .FirstOrDefault(static attribute => attribute.AttributeClass?.ToDisplayString() == AttributeName);

        if (attribute is not null &&
            attribute.ConstructorArguments.Length > 0 &&
            attribute.ConstructorArguments[0].Value is string name &&
            !string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        string result = type.Name;

        if (result.EndsWith("Syntax", StringComparison.Ordinal))
            result = result.Substring(0, result.Length - "Syntax".Length);

        if (result.StartsWith("Xaml", StringComparison.Ordinal))
            result = result.Substring("Xaml".Length);

        return result;
    }

    // ------------------------------------------------------------
    // Metadata generation
    // ------------------------------------------------------------

    private static void AppendMetadata(StringBuilder builder, INamedTypeSymbol type, IPropertySymbol[] properties, SourceProductionContext spc)
    {
        string ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();

        string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        var attributeProperties = properties
            .Where(static property => property.Name != "Content")
            .ToArray();

        var deserializableProperties = attributeProperties
            .Where(CanDeserializeProperty)
            .ToArray();

        AppendLine(builder, 0, "// <auto-generated/>");
        AppendLine(builder, 0, "#nullable enable");
        AppendLine(builder);

        if (!string.IsNullOrEmpty(ns))
        {
            AppendLine(builder, 0, $"namespace {ns};");
            AppendLine(builder);
        }

        AppendLine(builder, 0, $"public static class {type.Name}XamlMetadata");
        AppendLine(builder, 0, "{");

        AppendLine(builder, 1,
            $"public const string ElementName = {SymbolDisplay.FormatLiteral(GetElementName(type), true)};");

        // Property names

        AppendLine(builder);
        AppendLine(builder, 1, "public static readonly string[] PropertyNames =");
        AppendLine(builder, 1, "{");

        foreach (var property in properties)
            AppendLine(builder, 2, $"{SymbolDisplay.FormatLiteral(property.Name, true)},");

        AppendLine(builder, 1, "};");

        // Attribute writer

        AppendLine(builder);
        AppendLine(builder, 1,
            $"public static void WriteAttributes(global::System.Xml.XmlWriter writer, {typeName} control)");

        AppendLine(builder, 1, "{");

        foreach (var property in attributeProperties)
            AppendAttributeWriter(builder, property);

        AppendLine(builder, 1, "}");

        // Attribute reader

        AppendLine(builder);
        AppendLine(builder, 1,
            $"public static bool ReadAttribute({typeName} control, string name, string value)");

        AppendLine(builder, 1, "{");
        AppendLine(builder, 2, "switch (name)");
        AppendLine(builder, 2, "{");

        foreach (var property in deserializableProperties)
            AppendAttributeReader(builder, property);

        AppendLine(builder);
        AppendLine(builder, 3, "default:");
        AppendLine(builder, 4, "return false;");
        AppendLine(builder, 2, "}");
        AppendLine(builder, 1, "}");

        // Content reader

        if (IsContentControl(type))
        {
            var contentProperty = GetContentProperty(type);

            if (contentProperty is not null && IsWritableProperty(contentProperty))
            {
                AppendLine(builder);
                AppendContentReader(builder, type, contentProperty);
            }
        }

        AppendLine(builder, 0, "}");
    }

    // ------------------------------------------------------------
    // Registry generation
    // ------------------------------------------------------------

    private static void AppendRegistry(StringBuilder builder, ImmutableArray<INamedTypeSymbol> types)
    {
        var orderedTypes = types
            .OrderByDescending(GetInheritanceDepth)
            .ThenBy(static type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), StringComparer.Ordinal)
            .ToArray();

        AppendLine(builder, 0, "// <auto-generated/>");
        AppendLine(builder, 0, "#nullable enable");
        AppendLine(builder);
        AppendLine(builder, 0, "namespace XamlBlocksCompiler.Generation;");
        AppendLine(builder);
        AppendLine(builder, 0, "public static class GeneratedXamlControlRegistry");
        AppendLine(builder, 0, "{");

        // Element names

        AppendLine(builder, 1,
            "public static string? GetElementName(global::XamlBlocksCompiler.Syntax.XamlElementSyntax element)");

        AppendLine(builder, 1, "{");
        AppendLine(builder, 2, "return element switch");
        AppendLine(builder, 2, "{");

        foreach (var type in orderedTypes)
        {
            string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string metadata = GetMetadataTypeName(type);
            AppendLine(builder, 3, $"{typeName} => {metadata}.ElementName,");
        }

        AppendLine(builder, 3, "_ => null");
        AppendLine(builder, 2, "};");
        AppendLine(builder, 1, "}");

        // Attribute writers

        AppendLine(builder);
        AppendLine(builder, 1,
            "public static bool WriteAttributes(global::System.Xml.XmlWriter writer, global::XamlBlocksCompiler.Syntax.XamlElementSyntax element)");

        AppendLine(builder, 1, "{");
        AppendLine(builder, 2, "switch (element)");
        AppendLine(builder, 2, "{");

        foreach (var type in orderedTypes)
        {
            string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            string metadata = GetMetadataTypeName(type);

            AppendLine(builder, 3, $"case {typeName} control:");
            AppendLine(builder, 4, $"{metadata}.WriteAttributes(writer, control);");
            AppendLine(builder, 4, "return true;");
        }

        AppendLine(builder);
        AppendLine(builder, 3, "default:");
        AppendLine(builder, 4, "return false;");
        AppendLine(builder, 2, "}");
        AppendLine(builder, 1, "}");

        // Attribute readers

        AppendLine(builder);
        AppendLine(builder, 1,
            "public static bool ReadAttribute(global::XamlBlocksCompiler.Syntax.XamlElementSyntax element, string name, string value)");

        AppendLine(builder, 1, "{");
        AppendLine(builder, 2, "switch (element)");
        AppendLine(builder, 2, "{");

        foreach (var type in orderedTypes)
        {
            string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            string metadata = GetMetadataTypeName(type);

            AppendLine(builder, 3, $"case {typeName} control:");
            AppendLine(builder, 4, $"return {metadata}.ReadAttribute(control, name, value);");
        }

        AppendLine(builder);
        AppendLine(builder, 3, "default:");
        AppendLine(builder, 4, "return false;");
        AppendLine(builder, 2, "}");
        AppendLine(builder, 1, "}");

        // Content readers

        var contentTypes = orderedTypes
            .Where(IsContentControl)
            .Where(static type =>
            {
                var property = GetContentProperty(type);
                return property is not null && IsWritableProperty(property);
            })
            .ToArray();

        AppendLine(builder);
        AppendLine(builder, 1,
            "public static bool ReadContent(global::XamlBlocksCompiler.Syntax.XamlElementSyntax element, object? content)");

        AppendLine(builder, 1, "{");
        AppendLine(builder, 2, "switch (element)");
        AppendLine(builder, 2, "{");

        foreach (var type in contentTypes)
        {
            string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            string metadata = GetMetadataTypeName(type);

            AppendLine(builder, 3, $"case {typeName} control:");
            AppendLine(builder, 4, $"return {metadata}.ReadContent(control, content);");
        }

        AppendLine(builder);
        AppendLine(builder, 3, "default:");
        AppendLine(builder, 4, "return false;");
        AppendLine(builder, 2, "}");
        AppendLine(builder, 1, "}");

        // Element factory

        AppendLine(builder);
        AppendLine(builder, 1,
            "public static global::XamlBlocksCompiler.Syntax.XamlElementSyntax? CreateElement(string name)");

        AppendLine(builder, 1, "{");
        AppendLine(builder, 2, "return name switch");
        AppendLine(builder, 2, "{");

        foreach (var type in orderedTypes)
        {
            string metadata = GetMetadataTypeName(type);
            string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            AppendLine(builder, 3, $"{metadata}.ElementName => new {typeName}(),");
        }

        AppendLine(builder, 3, "_ => null");
        AppendLine(builder, 2, "};");
        AppendLine(builder, 1, "}");

        AppendLine(builder, 0, "}");
    }

    // ------------------------------------------------------------
    // StringBuilder helpers
    // ------------------------------------------------------------

    private static void AppendLine(StringBuilder builder, int indentation = 0, string value = "")
    {
        if (value.Length > 0)
            builder.Append(' ', indentation * 4);

        builder.AppendLine(value);
    }

    private static void AppendCode(StringBuilder builder, int indentation, string code)
    {
        foreach (string line in code.Split('\n'))
        {
            string trimmed = line.TrimEnd('\r');

            if (trimmed.Length == 0)
            {
                builder.AppendLine();
                continue;
            }

            builder.Append(' ', indentation * 4)
                .AppendLine(trimmed);
        }
    }

    // ------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------

    private static int GetInheritanceDepth(INamedTypeSymbol type)
    {
        int depth = 0;

        for (var current = type; current is not null; current = current.BaseType)
            depth++;

        return depth;
    }

    private static string EscapeIdentifier(string identifier)
    {
        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None ? "@" + identifier : identifier;
    }
}