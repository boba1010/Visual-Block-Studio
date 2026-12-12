#nullable enable

using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using XamlBlocksCompiler.Syntax;
using XamlBlocksCompiler.Syntax.Controls;

namespace XamlPreviewer;

public static class XamlFactory
{
    public static UIElement? Create(XamlElementSyntax element)
    {
        if (element is XamlPanelSyntax panel)
        {
            switch (panel)
            {
                case XamlGridSyntax gridSyntax:
                    return CreateGrid(gridSyntax);
            }
        }
        else if (element is XamlContentSyntax content)
        {
            switch (content)
            {
                case XamlButtonSyntax buttonSyntax:
                    return CreateButton(buttonSyntax);
            }
        }
        else if (element is XamlTextBlockSyntax text)
            return CreateTextBlock(text);

        return null;
    }

    public static Grid CreateGrid(XamlGridSyntax syntax)
    {
        var bgc = syntax.Background;

        var grid = new Grid
        {
            Width = syntax.Width,
            Height = syntax.Height,
            Background = new SolidColorBrush(ColorHelper.FromArgb(bgc.A, bgc.R, bgc.G, bgc.B)),
            HorizontalAlignment = (HorizontalAlignment)syntax.HorizontalAlignment,
            VerticalAlignment = (VerticalAlignment)syntax.VerticalAlignment,
            Padding = FromSyntaxThickness(syntax.Padding),
            Margin = FromSyntaxThickness(syntax.Margin),
        };

        foreach (var def in syntax.RowDefinitions)
            grid.RowDefinitions.Add(new() { Height = new(def.Value, (Microsoft.UI.Xaml.GridUnitType)def.GridUnitType)});

        foreach (var def in syntax.ColumnDefinitions)
            grid.ColumnDefinitions.Add(new() { Width = new(def.Value, (Microsoft.UI.Xaml.GridUnitType)def.GridUnitType)});

        foreach (var child in syntax.Children)
        {
            if (CreateElement(child) is UIElement element)
                grid.Children.Add(element);
        }

        SetAttachedProps(grid, syntax);

        return grid;
    }

    public static Button CreateButton(XamlButtonSyntax syntax)
    {
        var bgc = syntax.Background;

        var button = new Button
        {
            Width = syntax.Width,
            Height = syntax.Height,
            Background = new SolidColorBrush(ColorHelper.FromArgb(bgc.A, bgc.R, bgc.G, bgc.B)),
            HorizontalAlignment = (HorizontalAlignment)syntax.HorizontalAlignment,
            VerticalAlignment = (VerticalAlignment)syntax.VerticalAlignment,
            FontSize = syntax.FontSize,
            Padding = FromSyntaxThickness(syntax.Padding),
            Margin = FromSyntaxThickness(syntax.Margin)
        };

        if (syntax.Content is XamlElementSyntax element)
            button.Content = CreateElement(element);
        else
            button.Content = syntax.Content;

        SetAttachedProps(button, syntax);

        return button;
    }

    public static TextBlock CreateTextBlock(XamlTextBlockSyntax syntax)
    {
        var bgc = syntax.Foreground;

        var textBlock = new TextBlock
        {
            Width = syntax.Width,
            Height = syntax.Height,
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(bgc.A, bgc.R, bgc.G, bgc.B)),
            FontSize = syntax.FontSize,
            HorizontalAlignment = (HorizontalAlignment)syntax.HorizontalAlignment,
            VerticalAlignment = (VerticalAlignment)syntax.VerticalAlignment,
            Text = syntax.Text,
            Padding = FromSyntaxThickness(syntax.Padding),
            Margin = FromSyntaxThickness(syntax.Margin)
        };

        SetAttachedProps(textBlock, syntax);

        return textBlock;
    }

    public static UIElement? CreateElement(XamlElementSyntax syntax)
    {
        return syntax switch
        {
            XamlGridSyntax grid => CreateGrid(grid),
            XamlButtonSyntax button => CreateButton(button),
            XamlTextBlockSyntax textBlock => CreateTextBlock(textBlock),
            _ => throw new NotSupportedException($"Preview does not support {syntax.GetType().Name}.")
        };
    }

    private static void SetAttachedProps(FrameworkElement element, XamlControlSyntax syntax)
    {
        Grid.SetColumn(element, syntax.Grid_Column);
        Grid.SetRow(element, syntax.Grid_Row);
        if (syntax.Grid_ColumnSpan > 0)
            Grid.SetColumnSpan(element, syntax.Grid_ColumnSpan);
        if (syntax.Grid_RowSpan > 0)
            Grid.SetRowSpan(element, syntax.Grid_RowSpan);
    }

    private static Thickness FromSyntaxThickness(XamlBlocksCompiler.Models.Thickness thickness)
    {
        return new(thickness.Left, thickness.Top, thickness.Right, thickness.Bottom);
    }
}
