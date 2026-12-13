using Microsoft.UI;
using System.Collections.ObjectModel;
using Visual_Block_Studio.Helpers;
using XamlBlocksCompiler.Models;
using XamlBlocksCompiler.Syntax.Controls;
using GridLength = XamlBlocksCompiler.Syntax.Controls.GridLength;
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

                case "RowDefinitions":
                case "ColumnDefinitions":
                    AddGridDefinitionProperty(prop, (Grid)element, (XamlGridSyntax)control);
                    break;

                case "Grid_Row":
                case "Grid_Column":
                case "Grid_RowSpan":
                case "Grid_ColumnSpan":
                    if (element.Parent is not Grid || syntax.Parent is not XamlGridSyntax)
                        break;

                    AddGridAttachedProperties(prop, element, syntax);
                    break;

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

    private void AddGridDefinitionProperty(string name, Grid element, XamlGridSyntax syntax)
    {
        switch (name)
        {
            case "RowDefinitions":
                AddGridDefinitionProperty("Row Definitions", syntax.RowDefinitions, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        syntax.RowDefinitions = value;
                        element.RowDefinitions.Clear();
                        foreach (var def in value)
                            element.RowDefinitions.Add(new() { Height = new(def.Value, (Microsoft.UI.Xaml.GridUnitType)def.GridUnitType)});
                    });
                });
                break;

            case "ColumnDefinitions":
                AddGridDefinitionProperty("Column Definitions", syntax.ColumnDefinitions, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        syntax.ColumnDefinitions = value;
                        element.ColumnDefinitions.Clear();
                        foreach (var def in value)
                            element.ColumnDefinitions.Add(new() { Width = new(def.Value, (Microsoft.UI.Xaml.GridUnitType)def.GridUnitType) });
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

    private void AddNumberProperty(string name, double value, Action<double> onChanged, double min = 0, bool disableIfNaN = true)
    {
        propsContainer.Children.Add(new TextBlock
        {
            Text = name,
            FontSize = 13
        });

        var container = new Grid();

        var editor = new NumberBox
        {
            Value = double.IsNaN(value) ? min : value,
            Minimum = min,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
            IsEnabled = !double.IsNaN(value) && !disableIfNaN,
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

    private void AddGridDefinitionProperty(string name, List<GridLength> value, Action<List<GridLength>> onChanged)
    {
        propsContainer.Children.Add(new TextBlock
        {
            Text = name,
            FontSize = 13
        });

        var container = new Grid() { ColumnSpacing = 5, RowSpacing = 5 };
        container.ColumnDefinitions.Add(new() { Width = new(1, Microsoft.UI.Xaml.GridUnitType.Star) });
        container.ColumnDefinitions.Add(new() { Width = new(1, Microsoft.UI.Xaml.GridUnitType.Auto) });
        container.RowDefinitions.Add(new() { Height = new(1, Microsoft.UI.Xaml.GridUnitType.Star) });
        container.RowDefinitions.Add(new() { Height = new(1, Microsoft.UI.Xaml.GridUnitType.Star) });

        var defs = new ObservableCollection<GridLength>();
        foreach (var def in value)
            defs.Add(def);

        var definitionsBox = new ComboBox
        {
            Header = "Definitions",
            ItemsSource = defs,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            SelectedIndex = 0,
            IsEnabled = defs.Count > 0
        };

        if (App.Current.Resources.TryGetValue("GridLengthTemplate", out object resource)
            && resource is DataTemplateSelector template)
            definitionsBox.ItemTemplateSelector = template;

        var actionContainer = new StackPanel() { Spacing = 5, Orientation = Orientation.Horizontal };

        var addBtn = new Button
        {
            Content = new SymbolIcon(Symbol.Add),
            Padding = new(2),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Bottom
        };

        GridLength? selectedDef = value.Count > 0 ? value[0] : null;

        var removeBtn = new Button
        {
            Content = new SymbolIcon(Symbol.Remove),
            Padding = new(2),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Bottom,
            IsEnabled = selectedDef is not null
        };
        
        var defEditField = new NumberBox() { Value = selectedDef?.Value ?? 0, IsEnabled = selectedDef is not null, Header = "Value" };

        var typeBox = new ComboBox() 
        { 
            ItemsSource = Enum.GetValues<XamlBlocksCompiler.Syntax.Controls.GridUnitType>(),
            VerticalAlignment = VerticalAlignment.Bottom,
            IsEnabled = selectedDef is not null,
            SelectedIndex = (int)(selectedDef?.GridUnitType ?? 0)
        };

        bool isUpdating = false;
        var isNotEmpty = defs.Count > 0;

        typeBox.SelectionChanged += (_, _) =>
        {
            if (isUpdating)
                return;

            int index = definitionsBox.SelectedIndex;
            if (index >= 0 && index < defs.Count && typeBox.SelectedItem is XamlBlocksCompiler.Syntax.Controls.GridUnitType newUnit)
            {
                isUpdating = true;
                try
                {
                    defs[index] = defs[index].WithType(newUnit);
                    definitionsBox.SelectedIndex = index;
                    defEditField.IsEnabled = newUnit != XamlBlocksCompiler.Syntax.Controls.GridUnitType.Auto;
                    onChanged([.. defs]);
                }
                finally
                {
                    isUpdating = false;
                }
            }
        };

        addBtn.Click += (_, _) =>
        {
            defs.Add(new(1, XamlBlocksCompiler.Syntax.Controls.GridUnitType.Auto));
            definitionsBox.ItemsSource = defs;
            typeBox.SelectedValue = XamlBlocksCompiler.Syntax.Controls.GridUnitType.Auto;

            UpdateState();

            onChanged([.. defs]);
        };

        removeBtn.Click += (_, _) =>
        {
            var index = definitionsBox.SelectedIndex;

            if (!(index >= 0 && index < defs.Count))
                return;

            defs.RemoveAt(index);

            UpdateState();

            onChanged([.. defs]);
        };

        definitionsBox.SelectionChanged += (_, _) =>
        {
            if (definitionsBox.SelectedValue is GridLength def)
            {
                isUpdating = true;
                try
                {
                    defEditField.Value = def.Value;
                    defEditField.IsEnabled = def.GridUnitType != XamlBlocksCompiler.Syntax.Controls.GridUnitType.Auto;
                }
                finally
                {
                    isUpdating = false;
                }
            }
        };

        defEditField.ValueChanged += (_, args) =>
        {
            if (isUpdating)
                return;

            int index = definitionsBox.SelectedIndex;
            if (index >= 0 && index < defs.Count && !double.IsNaN(args.NewValue))
            {
                isUpdating = true;
                try
                {
                    defs[index] = defs[index].WithValue(args.NewValue);
                    definitionsBox.SelectedIndex = index;
                    onChanged([.. defs]);
                }
                finally
                {
                    isUpdating = false;
                }
            }
        };

        actionContainer.Children.Add(addBtn);
        actionContainer.Children.Add(removeBtn);

        Grid.SetColumn(definitionsBox, 0);
        Grid.SetColumn(defEditField, 0);
        Grid.SetColumn(actionContainer, 1);
        Grid.SetColumn(typeBox, 1);

        Grid.SetRow(definitionsBox, 0);
        Grid.SetRow(actionContainer, 0);
        Grid.SetRow(defEditField, 1);
        Grid.SetRow(typeBox, 1);

        container.Children.Add(definitionsBox);
        container.Children.Add(actionContainer);
        container.Children.Add(defEditField);
        container.Children.Add(typeBox);

        propsContainer.Children.Add(container);

        void UpdateState()
        {
            isNotEmpty = defs.Count > 0;
            definitionsBox.IsEnabled = isNotEmpty;
            defEditField.IsEnabled = isNotEmpty;
            typeBox.IsEnabled = isNotEmpty;
            removeBtn.IsEnabled = isNotEmpty;
        }
    }

    private void AddGridAttachedProperties(string name, FrameworkElement element, XamlControlSyntax syntax)
    {
        switch (name)
        {
            case "Grid_Row":
                AddNumberProperty("Grid.Row", syntax.Grid_Row, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        if (value < 0)
                            return;

                        syntax.Grid_Row = (int)value;
                        Grid.SetRow(element, (int)value);
                    });
                }, disableIfNaN: false);
                break;

            case "Grid_Column":
                AddNumberProperty("Grid.Column", syntax.Grid_Column, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        if (value < 0)
                            return;

                        syntax.Grid_Column = (int)value;
                        Grid.SetColumn(element, (int)value);
                    });
                }, disableIfNaN: false);
                break;

            case "Grid_RowSpan":
                AddNumberProperty("Grid.RowSpan", syntax.Grid_RowSpan, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        if (value < 1)
                            return;

                        syntax.Grid_RowSpan = (int)value;
                        Grid.SetRowSpan(element, (int)value);
                    });
                }, min: 1, disableIfNaN: false);
                break;

            case "Grid_ColumnSpan":
                AddNumberProperty("Grid.ColumnSpan", syntax.Grid_ColumnSpan, value =>
                {
                    OnPropertyChanged(() =>
                    {
                        if (double.IsNaN(value) || value < 1)
                            return;

                        syntax.Grid_ColumnSpan = (int)value;
                        Grid.SetColumnSpan(element, (int)value);
                    });
                }, min: 1, disableIfNaN: false);
                break;
        }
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