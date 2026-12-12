namespace XamlBlocksCompiler.Syntax.Controls;

[XamlControl]
public sealed class XamlGridSyntax : XamlPanelSyntax
{
    public List<GridLength> RowDefinitions { get; set; } = [];
    public List<GridLength> ColumnDefinitions { get; set; } = [];

    public XamlGridSyntax() : base("Grid")
    {
    }
}

public readonly struct GridLength(double value, GridUnitType type)
{
    private readonly double _unitValue = value;
    private static readonly GridLength s_auto = new(1.0, GridUnitType.Auto);

    public double Value
    {
        get
        {
            if (type != GridUnitType.Auto)
            {
                return _unitValue;
            }

            return s_auto._unitValue;
        }
    }

    public GridUnitType GridUnitType => type;

    public static GridLength Auto => s_auto;

    public GridLength(double pixels) : this(pixels, GridUnitType.Pixel)
    {
    }

    public GridLength WithValue(double newValue) => type == GridUnitType.Auto ? s_auto : new GridLength(newValue, type);

    public GridLength WithType(GridUnitType type) => type == GridUnitType.Auto ? s_auto : new GridLength(Value, type);

    public static GridLength Parse(string value)
    {
        if (string.Equals(value, "Auto", StringComparison.OrdinalIgnoreCase))
            return Auto;

        if (value.EndsWith('*'))
        {
            var numberPart = value.AsSpan(0, value.Length - 1).Trim();
            double factor = numberPart.IsEmpty
                ? 1.0
                : double.Parse(numberPart, System.Globalization.CultureInfo.InvariantCulture);

            return new GridLength(factor, GridUnitType.Star);
        }

        double pixels = double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        return new GridLength(pixels, GridUnitType.Pixel);
    }

    public override string ToString() => GridUnitType switch
    {
        GridUnitType.Auto => "Auto",
        GridUnitType.Star => Value == 1.0 ? "*" : $"{Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}*",
        _ => Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
    };
}

public enum GridUnitType
{
    Auto,
    Pixel,
    Star
}