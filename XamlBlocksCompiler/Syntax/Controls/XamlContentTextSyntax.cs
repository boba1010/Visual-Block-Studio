using XamlBlocksCompiler.Models;

namespace XamlBlocksCompiler.Syntax.Controls;

public abstract class XamlContentTextSyntax(string name) : XamlContentSyntax(name)
{
    public double FontSize { get; set; } = 16;

    public Color Foreground { get; set; } = Color.Create(255, 255, 255, 255);
}
