namespace Visual_Block_Studio.templates;

public sealed partial class GridLengthTemplateSelector : DataTemplateSelector
{
    public DataTemplate? StarTemplate { get; set; }
    public DataTemplate? PixelTemplate { get; set; }
    public DataTemplate? AutoTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item)
    {
        return item switch
        {
            GridLength { GridUnitType: GridUnitType.Star } when StarTemplate is not null => StarTemplate,
            GridLength { GridUnitType: GridUnitType.Pixel } when PixelTemplate is not null => PixelTemplate,
            GridLength { GridUnitType: GridUnitType.Auto } when AutoTemplate is not null => AutoTemplate,
            _ => base.SelectTemplateCore(item)
        };
    }

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
    {
        return SelectTemplateCore(item);
    }
}