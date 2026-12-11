using XamlBlocksCompiler.Models;

namespace XamlBlocksCompiler.Syntax.Controls;

public abstract class XamlControlSyntax(string name) : XamlElementSyntax(name)
{
    public double Width { get; set; } = double.NaN;
    public double Height { get; set; } = double.NaN;

    public Alignment VerticalAlignment { get; set; } = Alignment.Center;
    public Alignment HorizontalAlignment { get; set; } = Alignment.Center;

    public Thickness Margin { get; set; } = new(0);
    public Thickness Padding { get; set; } = new(0);

    public XamlControlSyntax? Parent { get; set; }
}
