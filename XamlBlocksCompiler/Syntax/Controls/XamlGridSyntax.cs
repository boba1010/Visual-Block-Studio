namespace XamlBlocksCompiler.Syntax.Controls;

[XamlControl]
public sealed class XamlGridSyntax : XamlPanelSyntax
{
    public List<GridLength> RowDefinitions { get; } = [];
    public List<GridLength> ColumnDefinitions { get; } = [];

    public XamlGridSyntax() : base("Grid")
    {
    }
}

public struct GridLength
{
    private readonly double _unitValue;
    private readonly GridUnitType _unitType;
    private static readonly GridLength s_auto = new(1.0, GridUnitType.Auto);

    public double Value
    {
        get
        {
            if (_unitType != GridUnitType.Auto)
            {
                return _unitValue;
            }

            return s_auto._unitValue;
        }
    }

    public GridUnitType GridUnitType => _unitType;

    public bool IsAbsolute => _unitType == GridUnitType.Pixel;

    public bool IsAuto => _unitType == GridUnitType.Auto;

    public bool IsStar => _unitType == GridUnitType.Star;

    public static GridLength Auto => s_auto;


    public GridLength(double pixels) : this(pixels, GridUnitType.Pixel)
    {
    }

    public GridLength(double value, GridUnitType type)
    {
        _unitType = type;
        _unitValue = value;
    }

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