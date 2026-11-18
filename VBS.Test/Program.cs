using XamlBlocksCompiler.Syntax.Controls;

var controls = XamlControlsPropertiesRegistry.Controls;

foreach (var control in controls)
{
    Console.WriteLine($"{control.Key} — {string.Join(", ", control.Value)}");
}