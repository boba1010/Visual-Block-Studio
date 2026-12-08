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
    private const string ColorTypeName = "XamlBlocksCompiler.Models.Color";
    private const string AlignmentTypeName = "XamlBlocksCompiler.Models.Alignment";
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

                string source = GenerateMetadata(type, properties);

                spc.AddSource(GetHintName(type), SourceText.From(source, Encoding.UTF8));
            });

        context.RegisterSourceOutput(
            controls.Collect(),
            static (spc, types) =>
            {
                string source = GenerateRegistry(types);

                spc.AddSource("XamlControlRegistry.g.cs", SourceText.From(source, Encoding.UTF8));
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
        return property.SetMethod?.DeclaredAccessibility ==
               Accessibility.Public;
    }

    private static string GetHintName(INamedTypeSymbol type)
    {
        string fullName = type.ToDisplayString(
            SymbolDisplayFormat.FullyQualifiedFormat);

        string safeName = new([.. fullName.Select(static c => char.IsLetterOrDigit(c) ? c : '_')]);

        return $"{safeName}.XamlMetadata.g.cs";
    }

    private static string GetMetadataTypeName(INamedTypeSymbol type)
    {
        string ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString() + ".";

        return $"global::{ns}{type.Name}XamlMetadata";
    }

    private static string GetTypeName(ITypeSymbol type)
    {
        return type.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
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

    private static bool IsNullable(ITypeSymbol type)
    {
        return type is INamedTypeSymbol
        {
            OriginalDefinition.SpecialType: SpecialType.System_Nullable_T
        };
    }

    private static bool IsType(ITypeSymbol type, SpecialType specialType)
    {
        return GetUnderlyingType(type).SpecialType == specialType;
    }

    private static bool IsNamedType(ITypeSymbol type, string metadataName)
    {
        return GetQualifiedTypeName(type) == metadataName;
    }

    private static bool IsColor(ITypeSymbol type)
    {
        return IsNamedType(type, ColorTypeName);
    }

    private static bool IsAlignment(ITypeSymbol type)
    {
        return IsNamedType(type, AlignmentTypeName);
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

    // ------------------------------------------------------------
    // GridLength support
    // ------------------------------------------------------------

    private static bool IsGridLengthList(IPropertySymbol property)
    {
        return property.Type is INamedTypeSymbol named
            && named.OriginalDefinition.SpecialType ==
               SpecialType.None
            && GetQualifiedTypeName(named.OriginalDefinition) ==
               "System.Collections.Generic.List<T>"
            && named.TypeArguments.Length == 1
            && IsNamedType(named.TypeArguments[0], GridLengthTypeName);
    }

    // ------------------------------------------------------------
    // Serialization support
    // ------------------------------------------------------------

    private static bool CanSerializeProperty(IPropertySymbol property)
    {
        if (IsGridLengthList(property))
            return true;

        ITypeSymbol type = GetUnderlyingType(property.Type);

        return IsType(type, SpecialType.System_String)
            || IsNumericType(type)
            || IsType(type, SpecialType.System_Boolean)
            || IsColor(type)
            || IsAlignment(type);
    }

    private static string GenerateValueExpression(IPropertySymbol property)
    {
        string identifier = EscapeIdentifier(property.Name);
        string value = $"control.{identifier}";

        if (IsColor(property.Type))
            return $"{value}.ToHex()";

        if (IsAlignment(property.Type))
        {
            string propertyName = property.Name;

            if (propertyName == "VerticalAlignment")
            {
                return $$"""
                ({{value}}.ToString() switch
                {
                    "Center" => "Center",
                    "Start" => "Top",
                    "End" => "Bottom",
                    "Stretch" => "Stretch",
                    _ => throw new global::System.ArgumentOutOfRangeException()
                })
                """;
            }

            if (propertyName == "HorizontalAlignment")
            {
                return $$"""
                ({{value}}.ToString() switch
                {
                    "Center" => "Center",
                    "Start" => "Left",
                    "End" => "Right",
                    "Stretch" => "Stretch",
                    _ => throw new global::System.ArgumentOutOfRangeException()
                })
                """;
            }
        }

        return $"global::System.Convert.ToString({value}, global::System.Globalization.CultureInfo.InvariantCulture)";
    }

    private static string GenerateAttributeWriter(IPropertySymbol property)
    {
        string propertyName = SymbolDisplay.FormatLiteral(property.Name, quote: true);

        string identifier = EscapeIdentifier(property.Name);

        if (IsGridLengthList(property))
        {
            return $$"""
            if (control.{{identifier}}.Count > 0)
            {
                writer.WriteAttributeString({{propertyName}}, string.Join(", ", control.{{identifier}}));
            }
            """;
        }

        string valueExpression = GenerateValueExpression(property);

        if (IsNumericType(property.Type))
        {
            return $$"""
            {
                var value = {{valueExpression}};

                if (value is not null &&
                    global::System.Double.TryParse(
                        value,
                        global::System.Globalization.NumberStyles.Float,
                        global::System.Globalization.CultureInfo.InvariantCulture,
                        out var number) &&
                    !global::System.Double.IsNaN(number) &&
                    !global::System.Double.IsInfinity(number))
                {
                    writer.WriteAttributeString({{propertyName}}, value);
                }
            }
            """;
        }

        return $$"""
        writer.WriteAttributeString({{propertyName}}, {{valueExpression}});
        """;
    }

    // ------------------------------------------------------------
    // Deserialization support
    // ------------------------------------------------------------

    private static bool CanDeserializeProperty(IPropertySymbol property)
    {
        return IsWritableProperty(property) && CanSerializeProperty(property);
    }

    private static string GenerateNumericAssignment(IPropertySymbol property, string identifier)
    {
        ITypeSymbol type = GetUnderlyingType(property.Type);

        string parser = type.SpecialType switch
        {
            SpecialType.System_Double => "double.Parse",
            SpecialType.System_Single => "float.Parse",
            SpecialType.System_Int32 => "int.Parse",
            SpecialType.System_Int64 => "long.Parse",
            SpecialType.System_Int16 => "short.Parse",
            SpecialType.System_Byte => "byte.Parse",
            SpecialType.System_Decimal => "decimal.Parse",
            _ => throw new InvalidOperationException($"Unsupported numeric type: {type}")
        };

        string expression = $$"""
        {{parser}}(value, global::System.Globalization.CultureInfo.InvariantCulture)
        """;

        if (IsNullable(property.Type))
        {
            return $$"""
            control.{{identifier}} = string.IsNullOrEmpty(value) ? null : {{expression}};
            """;
        }

        return $"control.{identifier} = {expression};";
    }

    private static string? GenerateAttributeReader(IPropertySymbol property)
    {
        string name = SymbolDisplay.FormatLiteral(property.Name, quote: true);

        string identifier = EscapeIdentifier(property.Name);

        if (IsGridLengthList(property))
        {
            return $$"""
            case {{name}}:
            {
                control.{{identifier}}.Clear();

                foreach (var rawPart in value.Split(
                    ',',
                    global::System.StringSplitOptions.RemoveEmptyEntries))
                {
                    var part = rawPart.Trim();

                    if (part.Length > 0)
                    {
                        control.{{identifier}}.Add(
                            global::XamlBlocksCompiler.Syntax.Controls.GridLength.Parse(part));
                    }
                }

                return true;
            }
            """;
        }

        string assignment;

        if (IsType(property.Type, SpecialType.System_String))
        {
            assignment = $"control.{identifier} = value;";
        }
        else if (IsNumericType(property.Type))
        {
            assignment = GenerateNumericAssignment(property, identifier);
        }
        else if (IsType(property.Type, SpecialType.System_Boolean))
        {
            assignment = IsNullable(property.Type)
                ? $"control.{identifier} = string.IsNullOrEmpty(value) ? null : bool.Parse(value);"
                : $"control.{identifier} = bool.Parse(value);";
        }
        else if (IsColor(property.Type))
        {
            assignment = $"control.{identifier} = global::XamlBlocksCompiler.Models.Color.FromHex(value);";
        }
        else if (IsAlignment(property.Type))
        {
            string alignment = property.Name switch
            {
                "VerticalAlignment" => """
                value switch
                {
                    "Center" => global::XamlBlocksCompiler.Models.Alignment.Center,
                    "Top" => global::XamlBlocksCompiler.Models.Alignment.Start,
                    "Bottom" => global::XamlBlocksCompiler.Models.Alignment.End,
                    "Stretch" => global::XamlBlocksCompiler.Models.Alignment.Stretch,
                    _ => throw new global::System.FormatException(
                        $"Invalid VerticalAlignment: {value}")
                }
                """,

                "HorizontalAlignment" => """
                value switch
                {
                    "Center" => global::XamlBlocksCompiler.Models.Alignment.Center,
                    "Left" => global::XamlBlocksCompiler.Models.Alignment.Start,
                    "Right" => global::XamlBlocksCompiler.Models.Alignment.End,
                    "Stretch" => global::XamlBlocksCompiler.Models.Alignment.Stretch,
                    _ => throw new global::System.FormatException(
                        $"Invalid HorizontalAlignment: {value}")
                }
                """,

                _ => throw new InvalidOperationException($"Unsupported Alignment property: {property.Name}")
            };

            assignment = $"control.{identifier} = {alignment};";
        }
        else
        {
            return null;
        }

        return $$"""
        case {{name}}:
        {
            {{assignment}}
            return true;
        }
        """;
    }

    // ------------------------------------------------------------
    // Content control detection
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
        return GetProperties(type)
            .FirstOrDefault(static property => property.Name == "Content");
    }

    private static string GenerateContentReader(INamedTypeSymbol type, IPropertySymbol contentProperty)
    {
        string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        string propertyName = EscapeIdentifier(contentProperty.Name);

        return $$"""
        public static bool ReadContent({{typeName}} control, object? content)
        {
            control.{{propertyName}} = content;
            return true;
        }
        """;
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

    private static string GenerateMetadata(INamedTypeSymbol type, IPropertySymbol[] properties)
    {
        string ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();

        string namespaceDeclaration = string.IsNullOrEmpty(ns) ? "" : $"namespace {ns};";

        string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        string propertyNames = string.Join(
            ",\n        ",
            properties.Select(property => SymbolDisplay.FormatLiteral(property.Name, true)));

        var attributeProperties = properties
            .Where(static property => property.Name != "Content")
            .ToArray();

        // Only serialize properties with supported value representations.
        var serializableProperties = attributeProperties
            .Where(CanSerializeProperty)
            .ToArray();

        string attributeWriters = string.Join("\n", serializableProperties.Select(GenerateAttributeWriter));

        // Only generate readers for publicly writable properties.
        var deserializableProperties = attributeProperties
            .Where(CanDeserializeProperty)
            .ToArray();

        string attributeReaders = string.Join(
            "\n",
            deserializableProperties
                .Select(GenerateAttributeReader)
                .Where(static reader => reader is not null));

        string contentReader = "";

        if (IsContentControl(type))
        {
            var contentProperty = GetContentProperty(type);

            if (contentProperty is not null && IsWritableProperty(contentProperty))
                contentReader = GenerateContentReader(type, contentProperty);
        }

        return $$"""
        // <auto-generated/>
        #nullable enable

        {{namespaceDeclaration}}

        public static class {{type.Name}}XamlMetadata
        {
            public const string ElementName = {{SymbolDisplay.FormatLiteral(GetElementName(type), true)}};

            public static readonly string[] PropertyNames =
            {
                {{propertyNames}}
            };

            public static void WriteAttributes(global::System.Xml.XmlWriter writer, {{typeName}} control)
            {
                {{attributeWriters}}
            }

            public static bool ReadAttribute({{typeName}} control, string name, string value)
            {
                switch (name)
                {
                    {{attributeReaders}}

                    default:
                        return false;
                }
            }

            {{contentReader}}
        }
        """;
    }

    // ------------------------------------------------------------
    // Registry generation
    // ------------------------------------------------------------

    private static string GenerateRegistry(ImmutableArray<INamedTypeSymbol> types)
    {
        var orderedTypes = types
            .OrderByDescending(GetInheritanceDepth)
            .ThenBy(static type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), StringComparer.Ordinal)
            .ToArray();

        string elementNameCases = string.Join(
            "\n",
            orderedTypes.Select(type =>
            {
                string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

                string metadata = GetMetadataTypeName(type);

                return $"{typeName} => {metadata}.ElementName,";
            }));

        string writerCases = string.Join(
            "\n",
            orderedTypes.Select(type =>
            {
                string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

                string metadata = GetMetadataTypeName(type);

                return $$"""
                case {{typeName}} control:
                    {{metadata}}.WriteAttributes(writer, control);
                    return true;
                """;
            }));

        string readerCases = string.Join(
            "\n",
            orderedTypes.Select(type =>
            {
                string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

                string metadata = GetMetadataTypeName(type);

                return $$"""
                case {{typeName}} control:
                    return {{metadata}}.ReadAttribute(control, name, value);
                """;
            }));

        var contentTypes = orderedTypes
            .Where(IsContentControl)
            .Where(type =>
            {
                var property = GetContentProperty(type);

                return property is not null && IsWritableProperty(property);
            })
            .ToArray();

        string contentCases = string.Join(
            "\n",
            contentTypes.Select(type =>
            {
                string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

                string metadata = GetMetadataTypeName(type);

                return $$"""
                case {{typeName}} control:
                    return {{metadata}}.ReadContent(control, content);
                """;
            }));

        string factoryCases = string.Join(
            "\n",
            orderedTypes.Select(type =>
            {
                string metadata = GetMetadataTypeName(type);

                string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

                return $"{metadata}.ElementName => new {typeName}(),";
            }));

        return $$"""
        // <auto-generated/>
        #nullable enable

        namespace XamlBlocksCompiler.Generation;

        public static class GeneratedXamlControlRegistry
        {
            public static string? GetElementName(global::XamlBlocksCompiler.Syntax.XamlElementSyntax element)
            {
                return element switch
                {
                    {{elementNameCases}}

                    _ => null
                };
            }

            public static bool WriteAttributes(
                global::System.Xml.XmlWriter writer,
                global::XamlBlocksCompiler.Syntax.XamlElementSyntax element)
            {
                switch (element)
                {
                    {{writerCases}}

                    default:
                        return false;
                }
            }

            public static bool ReadAttribute(global::XamlBlocksCompiler.Syntax.XamlElementSyntax element, string name, string value)
            {
                switch (element)
                {
                    {{readerCases}}

                    default:
                        return false;
                }
            }

            public static bool ReadContent(global::XamlBlocksCompiler.Syntax.XamlElementSyntax element, object? content)
            {
                switch (element)
                {
                    {{contentCases}}

                    default:
                        return false;
                }
            }

            public static global::XamlBlocksCompiler.Syntax.XamlElementSyntax? CreateElement(string name)
            {
                return name switch
                {
                    {{factoryCases}}

                    _ => null
                };
            }
        }
        """;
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