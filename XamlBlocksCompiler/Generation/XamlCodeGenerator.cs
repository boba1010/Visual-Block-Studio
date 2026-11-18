using System.Globalization;
using System.Xml;
using XamlBlocksCompiler.Syntax;
using XamlBlocksCompiler.Syntax.Controls;

namespace XamlBlocksCompiler.Generation;

public sealed class XamlCodeGenerator
{
    public string Generate(XamlBlockSyntax root)
    {
        ArgumentNullException.ThrowIfNull(root);

        using var output = new StringWriter();
        using var writer = XmlWriter.Create(output, new XmlWriterSettings
        {
            Indent = true,
            IndentChars = "    ",
            OmitXmlDeclaration = true,
            NewLineChars = "\n",
            NewLineHandling = NewLineHandling.Replace
        });

        WriteNode(writer, root);

        writer.Flush();
        return output.ToString();
    }

    private static void WriteNode(XmlWriter writer, object node)
    {
        switch (node)
        {
            case XamlElementSyntax element:
                WriteElement(writer, element);
                break;

            default:
                throw new NotSupportedException($"Unsupported XAML syntax node: {node.GetType().Name}");
        }
    }

    private static void WriteElement(XmlWriter writer, XamlElementSyntax element)
    {
        writer.WriteStartElement(element.Name);

        WriteGeneratedAttributes(writer, element);

        switch (element)
        {
            case XamlPanelSyntax panel:
                foreach (var child in panel.Children)
                    WriteNode(writer, child);
                break;

            case XamlContentSyntax content when content.Content is not null:
                if (content.Content is XamlElementSyntax or XamlPropertySyntax)
                    WriteNode(writer, content.Content);
                else
                    writer.WriteAttributeString("Content", Convert.ToString(content.Content, CultureInfo.InvariantCulture));
                break;
        }

        writer.WriteEndElement();
    }

    private static void WriteGeneratedAttributes(XmlWriter writer, XamlElementSyntax element)
    {
        if (!GeneratedXamlControlRegistry.WriteAttributes(writer, element))
            throw new NotSupportedException($"No metadata registered for {element.GetType().Name}");
    }
}
