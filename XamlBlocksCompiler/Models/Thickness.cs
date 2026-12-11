using System.Globalization;

namespace XamlBlocksCompiler.Models;

public struct Thickness
{
    public double Left;
    public double Right;
    public double Top;
    public double Bottom;

    public Thickness(double left, double top, double right, double bottom)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }

    public Thickness(double vertical, double horizontal)
    {
        Left = horizontal;
        Right = horizontal;
        Top = vertical;
        Bottom = vertical;
    }

    public Thickness(double unified)
    {
        Left = unified;
        Right = unified;
        Top = unified;
        Bottom = unified;
    }

    public static Thickness Parse(string value)
    {
        var parts = value.Split(',');

        if (parts.Length != 4)
            throw new FormatException("Invalid Thickness.");

        return new Thickness(
            double.Parse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture),
            double.Parse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture),
            double.Parse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture),
            double.Parse(parts[3].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture));
    }

    public override readonly string ToString()
    {
        return $"{Left}, {Top}, {Right}, {Bottom}";
    }
}
