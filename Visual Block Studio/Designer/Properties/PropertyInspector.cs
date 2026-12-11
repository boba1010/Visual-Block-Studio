using Microsoft.UI;
using Visual_Block_Studio.Helpers;
using XamlBlocksCompiler.Models;
using XamlBlocksCompiler.Syntax.Controls;
using Thickness = XamlBlocksCompiler.Models.Thickness;

namespace Visual_Block_Studio.Designer.Properties;

public sealed class PropertyInspector(Panel propsContainer, XamlDesignerDocument document, Action updateSelection)
{
    public void Inspect(FrameworkElement element)
    {
        propsContainer.Children.Clear();

        if (!document.TryGetSyntax(element, out var syntax))
            return;

        if (syntax is not XamlControlSyntax control)
            return;

        if (!XamlControlsPropertiesRegistry.Controls.TryGetValue(control.Name, out var properties))
            return;

        foreach (var prop in properties)
        {
            switch (prop)
            {
                case "Content":
                    AddContentProperty(element, (XamlContentSyntax)control);
                    break;
                case "Text":
                    AddTextProperty(element, (XamlTextBlockSyntax)control);
                    break;
                case "FontSize":
                    AddFontSizeProperty(element, control);
                    break;
                case "Background":
                    AddBackgroundProperty(element, control);
                    break;
                case "Foreground":
                    {
                        if (control is XamlTextBlockSyntax text)
                            AddForegroundProperty(element, text);
                        else if (control is XamlContentTextSyntax content)
                            AddForegroundProperty(element, content);
                        break;
                    }
                //case "RowDefinitions":
                //case "ColumnDefinitions":
                //    AddGridDefinitionProperty(element, (XamlGridSyntax)control, prop);
                //    break;
                case "Width":
                case "Height":
                    AddSizeProperty(prop, element, control);
                    break;
                case "Padding":
                case "Margin":
                    AddThicknessProperty(prop, element, control);
                    break;
                case "VerticalAlignment":
                case "HorizontalAlignment":
                    AddAlignmentProperty(prop, element, control);
                    break;
            }
        }
    }

    private static SolidColorBrush CreateBrush(Color value) => new(ColorHelper.FromArgb(value.A, value.R, value.G, value.B));

    private void AddFontSizeProperty(FrameworkElement element, XamlControlSyntax syntax)
    {
        switch (syntax)
        {
            case XamlTextBlockSyntax text:
                AddNumberProperty("Font size", text.FontSize, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        text.FontSize = value;
                        (element as TextBlock)?.FontSize = value;
                    });
                });
                break;
            case XamlContentTextSyntax content:
                AddNumberProperty("Font size", content.FontSize, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        content.FontSize = value;
                        var contentControl = element as ContentControl;
                        contentControl?.FontSize = value;
                    });
                });
                break;
        }
    }

    private void AddContentProperty(FrameworkElement element, XamlContentSyntax content)
    {
        AddStringProperty("Content", content.Content?.ToString(), value =>
        {
            content.Content = value;

            switch (element)
            {
                case ContentControl control:
                    control.Content = value;
                    break;

                case ContentPresenter presenter:
                    presenter.Content = value;
                    break;
            }
        });
    }

    private void AddTextProperty(FrameworkElement element, XamlTextBlockSyntax text)
    {
        AddStringProperty("Text", text.Text, value =>
        {
            text.Text = value;

            if (element is TextBlock textBlock)
                textBlock.Text = value;
        });
    }

    private void AddSizeProperty(string name, FrameworkElement element, XamlControlSyntax syntax)
    {
        switch (name)
        {
            case "Width":
                AddNumberSizeProperty(name, syntax.Width, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        syntax.Width = value;
                        element.Width = value;
                    });
                });
                break;

            case "Height":
                AddNumberSizeProperty(name, syntax.Height, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        syntax.Height = value;
                        element.Height = value;
                    });
                });
                break;
        }
    }

    private void AddThicknessProperty(string name, FrameworkElement element, XamlControlSyntax syntax)
    {
        switch (name)
        {
            case "Padding":
                AddThicknessProperty(name, syntax.Padding, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        switch (element)
                        {
                            case Control control:
                                syntax.Padding = value;
                                control.Padding = value.FromSyntaxThickness();
                                break;
                            case Grid grid:
                                syntax.Padding = value;
                                grid.Padding = value.FromSyntaxThickness();
                                break;
                            case TextBlock textBlock:
                                syntax.Padding = value;
                                textBlock.Padding = value.FromSyntaxThickness();
                                break;
                        }
                    });
                });
                break;

            case "Margin":
                AddThicknessProperty(name, syntax.Margin, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        syntax.Margin = value;
                        element.Margin = value.FromSyntaxThickness();
                    });
                });
                break;
        }
    }

    private void AddForegroundProperty(FrameworkElement element, XamlTextBlockSyntax syntax)
    {
        AddColorProperty("Foreground", syntax.Foreground, value =>
        {
            OnPropertyChanged(() =>
            {
                syntax.Foreground = value;

                if (element is TextBlock text)
                    text.Foreground = CreateBrush(value);
            });
        });
    }

    private void AddForegroundProperty(FrameworkElement element, XamlContentTextSyntax syntax)
    {
        AddColorProperty("Foreground", syntax.Foreground, value =>
        {
            OnPropertyChanged(() =>
            {
                syntax.Foreground = value;

                if (element is ContentControl contentControl)
                    contentControl.Foreground = CreateBrush(value);
            });
        });
    }

    private void AddBackgroundProperty(FrameworkElement element, XamlControlSyntax syntax)
    {
        switch (syntax)
        {
            case XamlContentSyntax content:
                AddColorProperty("Background", content.Background, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        content.Background = value;

                        if (element is ContentControl control)
                            control.Background = CreateBrush(value);
                    });
                });
                break;

            case XamlPanelSyntax panel:
                AddColorProperty("Background", panel.Background, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        panel.Background = value;

                        if (element is Panel control)
                            control.Background = CreateBrush(value);
                    });
                });
                break;
        }
    }

    private void AddAlignmentProperty(string name, FrameworkElement element, XamlControlSyntax syntax)
    {
        switch (name)
        {
            case "VerticalAlignment":
                AddAlignmentProperty("Vertical Alignment", syntax.VerticalAlignment, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        syntax.VerticalAlignment = value;
                        element.VerticalAlignment = (VerticalAlignment)value;
                    });
                });
                break;

            case "HorizontalAlignment":
                AddAlignmentProperty("Horizontal Alignment", syntax.HorizontalAlignment, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        syntax.HorizontalAlignment = value;
                        element.HorizontalAlignment = (HorizontalAlignment)value;
                    });
                });
                break;
        }
    }

    private void AddStringProperty(string name, string? content, Action<string> onChanged)
    {
        propsContainer.Children.Add(new TextBlock
        {
            Text = name,
            FontSize = 13
        });

        var editor = new TextBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Text = content,
        };

        editor.TextChanged += (sender, args) =>
        {
            var textBox = (TextBox)sender;
            onChanged(textBox.Text);
        };

        propsContainer.Children.Add(editor);
    }

    private void AddAlignmentProperty(string name, Alignment alignment, Action<Alignment> onChanged)
    {
        propsContainer.Children.Add(new TextBlock
        {
            Text = name,
            FontSize = 13
        });

        var editor = new ComboBox
        {
            ItemsSource = Enum.GetValues<Alignment>(),
            SelectedItem = alignment,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        editor.SelectionChanged += (sender, args) =>
        {
            var comboBox = (ComboBox)sender;

            var picked = (Alignment)comboBox.SelectedItem;
            onChanged(picked);
        };

        propsContainer.Children.Add(editor);
    }

    private void AddColorProperty(string name, Color color, Action<Color> onChanged)
    {
        propsContainer.Children.Add(new TextBlock
        {
            Text = name,
            FontSize = 13
        });

        var editor = new ColorPicker
        {
            Color = Microsoft.UI.ColorHelper.FromArgb(color.A, color.R, color.G, color.B),
            IsAlphaEnabled = true,
        };

        editor.ColorChanged += (_, args) =>
        {
            var picked = args.NewColor;
            onChanged(Color.Create(picked.R, picked.G, picked.B, picked.A));
        };

        propsContainer.Children.Add(editor);
    }

    private void AddNumberProperty(string name, double value, Action<double> onChanged)
    {
        propsContainer.Children.Add(new TextBlock
        {
            Text = name,
            FontSize = 13
        });

        var container = new Grid();

        var editor = new NumberBox
        {
            Value = double.IsNaN(value) ? 0 : value,
            Minimum = 0,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
            IsEnabled = !double.IsNaN(value),
            VerticalAlignment = VerticalAlignment.Center
        };

        editor.ValueChanged += (_, args) =>
        {
            onChanged(args.NewValue);
        };

        container.Children.Add(editor);

        propsContainer.Children.Add(container);
    }

    private void AddNumberSizeProperty(string name, double value, Action<double> onChanged)
    {
        propsContainer.Children.Add(new TextBlock
        {
            Text = name,
            FontSize = 13
        });

        var container = new Grid() { ColumnSpacing = 10 };
        container.ColumnDefinitions.Add(new() { Width = new(50) });
        container.ColumnDefinitions.Add(new() { Width = new(1, Microsoft.UI.Xaml.GridUnitType.Star) });

        var autoToggle = new ToggleSwitch
        {
            Header = "Auto",
            IsOn = double.IsNaN(value)
        };

        var editor = new NumberBox
        {
            Value = double.IsNaN(value) ? 0 : value,
            Minimum = 0,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
            IsEnabled = !double.IsNaN(value),
            VerticalAlignment = VerticalAlignment.Center
        };

        autoToggle.Toggled += (_, args) =>
        {
            editor.IsEnabled = !autoToggle.IsOn;
            onChanged(autoToggle.IsOn ? double.NaN : editor.Value);
        };

        editor.ValueChanged += (_, args) =>
        {
            if (!autoToggle.IsOn && double.IsFinite(args.NewValue))
                onChanged(args.NewValue);
        };

        Grid.SetColumn(autoToggle, 0);
        Grid.SetColumn(editor, 1);

        container.Children.Add(autoToggle);
        container.Children.Add(editor);

        propsContainer.Children.Add(container);
    }

    private void AddThicknessProperty(string name, Thickness value, Action<Thickness> onChanged)
    {
        propsContainer.Children.Add(new TextBlock
        {
            Text = name,
            FontSize = 13
        });

        var container = new Grid() { ColumnSpacing = 5 };
        container.ColumnDefinitions.Add(new() { Width = new(1, Microsoft.UI.Xaml.GridUnitType.Star) });
        container.ColumnDefinitions.Add(new() { Width = new(1, Microsoft.UI.Xaml.GridUnitType.Star) });
        container.ColumnDefinitions.Add(new() { Width = new(1, Microsoft.UI.Xaml.GridUnitType.Star) });
        container.ColumnDefinitions.Add(new() { Width = new(1, Microsoft.UI.Xaml.GridUnitType.Star) });

        var min = 0;
        var SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact;
        var alignment = VerticalAlignment.Center;

        var leftField = new NumberBox
        {
            Value = value.Left,
            Minimum = min,
            SpinButtonPlacementMode = SpinButtonPlacementMode,
            VerticalAlignment = alignment,
            Header = "Left"
        };

        var topField = new NumberBox
        {
            Value = value.Top,
            Minimum = min,
            SpinButtonPlacementMode = SpinButtonPlacementMode,
            VerticalAlignment = alignment,
            Header = "Top"
        };

        var rightField = new NumberBox
        {
            Value = value.Right,
            Minimum = min,
            SpinButtonPlacementMode = SpinButtonPlacementMode,
            VerticalAlignment = alignment,
            Header = "Right"
        };

        var bottomField = new NumberBox
        {
            Value = value.Bottom,
            Minimum = min,
            SpinButtonPlacementMode = SpinButtonPlacementMode,
            VerticalAlignment = alignment,
            Header = "Bottom"
        };

        leftField.ValueChanged += (_, args) =>
        {
            onChanged(new(args.NewValue, topField.Value, rightField.Value, bottomField.Value));
        };

        topField.ValueChanged += (_, args) =>
        {
            onChanged(new(leftField.Value, args.NewValue, rightField.Value, bottomField.Value));
        };

        rightField.ValueChanged += (_, args) =>
        {
            onChanged(new(leftField.Value, topField.Value, args.NewValue, bottomField.Value));
        };

        bottomField.ValueChanged += (_, args) =>
        {
            onChanged(new(leftField.Value, topField.Value, rightField.Value, args.NewValue));
        };

        Grid.SetColumn(leftField, 0);
        Grid.SetColumn(topField, 1);
        Grid.SetColumn(rightField, 2);
        Grid.SetColumn(bottomField, 3);

        container.Children.Add(leftField);
        container.Children.Add(topField);
        container.Children.Add(rightField);
        container.Children.Add(bottomField);

        propsContainer.Children.Add(container);
    }

    private void OnPropertyChanged(Action update)
    {
        update();
        updateSelection();
    }

    public void Clear()
    {
        propsContainer.Children.Clear();
    }
}