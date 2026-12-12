# Visual Block Studio Gen 2

**A dedicated visual designer for XAML.**

Visual Block Studio Gen 2 (VBS Gen2) is a Windows desktop application designed to make creating and editing XAML interfaces more visual and accessible.

Instead of manually writing every layout element and property, developers can build interfaces using a visual design surface, configure controls through a property inspector, preview their work, and generate clean XAML ready to use in Visual Studio.

VBS Gen2 is designed to complement existing development tools rather than replace them.

## Features

### Visual XAML Designer
- Add controls directly from the toolbox.
- Build layouts using supported container controls.
- Select elements directly on the design surface.
- Configure control properties through the property inspector.
- Edit layout dimensions, alignment, colors, and content.

### XAML Loading
- Load existing XAML documents.
- Parse XAML into an internal syntax representation.
- Reconstruct visual elements from the parsed document.
- Edit imported layouts through the visual designer.

### Live Preview
- Preview layouts in a separate window.
- Fullscreen preview support.
- Interactive preview mode for testing control interactions.

### XAML Generation
- Generate XAML from the internal syntax tree.
- Serialize elements and their properties.
- Preserve nested control structures.
- Copy generated XAML directly to the system clipboard.

### Source Generation
VBS Gen2 uses Roslyn source generation to automate control metadata registration.

Controls marked with the appropriate metadata attribute can participate in the generated serialization system without requiring manual registration in the main XAML generator.

## Architecture

VBS Gen2 uses a syntax-based architecture to separate the visual representation from the generated XAML.

```text
       Existing XAML
             |
             v
        XAML Parser
             |
             v
      XAML Syntax Tree
             |
             v
      Visual Designer
             |
       Property Editing
             |
             v
      Updated Syntax Tree
             |
             v
      XAML Code Generator
             |
             v
        Generated XAML
             |
             v
          Clipboard
             |
             v
       Visual Studio
```

The internal syntax tree acts as the source of truth for the designer. Visual controls are associated with their corresponding syntax nodes, allowing property changes to update the underlying representation.

## Technology

- **C#** — Main application and compiler implementation.
- **WinUI 3** — Native Windows user interface.
- **.NET** — Application runtime.
- **System.Xml** — XML parsing and serialization.
- **Roslyn Source Generators** — Automatic control metadata generation.

## Intended Workflow

VBS Gen2 is designed around a simple workflow:

1. Open an existing XAML document or start a new design.
2. Add and configure controls visually.
3. Preview the resulting interface.
4. Generate the XAML.
5. Copy the generated code.
6. Paste it into your Visual Studio project.

No project management, solution explorer, build system, or debugging environment is intended to be part of VBS 2G.

It focuses on one job: **visual XAML editing.**

## Development Status

VBS Gen2 is currently under development.

| Feature | Status |
|---|---|
| Visual designer | Implemented |
| Toolbox | Implemented |
| Property inspector | Implemented |
| XAML Loading | Implemented |
| Fullscreen preview | Implemented |
| Interactive preview | Implemented |
| XAML generation | Implemented |
| Clipboard integration | Implemented |
| Document saving | Implemented |
| Adding new files | Implemented |
| Opening files | Implemented |
| Deleting elements | Implemented |
| Undo/Redo | Not Implemented Yet |

## Supported XAML Reference

## Supported Controls

| Control | Type | Description |
|---|---|---|
| `Grid` | Panel | Container for nested controls. |
| `Button` | Content | Interactive button with text or content. |
| `TextBlock` | Control | Displays text. |

## Supported Properties

### Global Properties
| Property | Type | Example |
|---|---|---|
| `Width` | `double` | `200` |
| `Height` | `double` | `120` |
| `VerticalAlignment` | `Alignment` | `Center` |
| `HorizontalAlignment` | `Alignment` | `Center` |
| `Padding` | `Thickness` | `0, 10, 0, 10` |
| `Margin` | `Thickness` | `0, 0, 0, 80` |
| `Grid_Row` | `int` | `1` |
| `Grid_Column` | `int` | `0` |
| `Grid_RowSpan` | `int` | `2` |
| `Grid_ColumnSpan` | `int` | `3` |

### Grid

| Property | Type | Example |
|---|---|---|
| `Background` | `Color` | `#FF236EFF` |
| `RowDefinitions` | `List<GridLength>`| `Auto, *, Auto` |
| `ColumnDefinitions` | `List<GridLength>`| `Auto, *, Auto` |


### Button

| Property | Type | Example |
|---|---|---|
| `Background` | `Color` | `#FF236EFF` |
| `Foreground` | Color | `#FFFFFFFF` |
| `FontSize` | `double` | `16` |
| `Content` | Object / Text | `Button` |

### TextBlock

| Property | Type | Example |
|---|---|---|
| `Text` | String | `Hello, world!` |
| `FontSize` | `double` | `16` |
| `Foreground` | Color | `#FFFFFFFF` |

## Alignment Values

- `Left`
- `Center`
- `Right`
- `Stretch`
- `Top`
- `Bottom`

## Color Format

Colors use hexadecimal ARGB notation:

`#AARRGGBB`

Examples:
- `#FFFF0000` — Red
- `#FF00FF00` — Green
- `#FF0000FF` — Blue
- `#FFFFFFFF` — White
- `#FF000000` — Black
- `#00000000` — Transparent

## Thickness Constructors
- `new Thickness(double unified);`
- `new Thickness(double left, double top, double right, double bottom);`
- `new Thickness(double vertical, double horizontal);`

## Example

```xml
<Grid 
Background="#FF236EFF"
Width="200"
Height="120"
Padding="10, 10, 10, 10"
Margin="0, 0, 0, 0"
Grid.Row="0" 
Grid.Column="0"
Grid.RowSpan="1"
Grid.ColumnSpan="1"
VerticalAlignment="Center"
HorizontalAlignment="Center"
RowDefinitions="Auto, Auto">

    <TextBlock 
	Grid.Row="0" 
	Grid.Column="0"
	Grid.RowSpan="1"
	Grid.ColumnSpan="1"
	Text="Hello, world!"
	FontSize="16"
	Foreground="#FFFFFFFF"
	VerticalAlignment="Center"
	HorizontalAlignment="Center" />
	
   <Button 
   	Content="Click me!" 
   	Grid.Row="1" 
   	Grid.Column="0"
   	Grid.RowSpan="1"
   	Grid.ColumnSpan="1"
   	HorizontalAlignment="Center" />
</Grid>
```

## Notes

- Controls can be nested inside supported panel controls.
- Properties are specified using standard XAML attribute syntax.
- Unsupported controls and properties are not guaranteed to import correctly.

## How to Install & Run

Visual Block Studio Gen 2 provides three ways to run on **Windows 10 (1809+) / Windows 11**:

### 1. First-Time Installer (`SFX` — Recommended)
1. Download the **`*.exe`** executable from the [Assets](https://github.com/boba1010/Visual-Block-Studio/releases/) section in any release.
2. Run it **once** to complete the initial setup and trust configuration—after this one-time run, you can install and update directly using the **`.msix`** packages forever.

### 2. MSIX App Package (Direct Updates After First-Time Setup)
1. Download the **`.msix`** package from [Assets](https://github.com/boba1010/Visual-Block-Studio/releases/).
2. Double-click the **`.msix`** file to install or update cleanly via Windows App Installer. *(Requires running the `SFX` installer once on your PC first.)*

### 3. Portable Archive (No Installation / USB-Ready)
1. Download the **`*.zip`** archive from [Assets](https://github.com/boba1010/Visual-Block-Studio/releases/).
2. Extract the folder to any directory on your PC.
3. Run **`Visual Block Studio.exe`** directly from the extracted folder. *(If the Windows App Runtime is missing, the portable build's startup check will automatically detect it and prompt you with a direct download link.)*


## Philosophy

VBS Gen2 isn't intended to compete with Visual Studio.

Visual Studio already provides a complete development environment. VBS Gen2 instead focuses on improving one particular part of that workflow: designing XAML interfaces.

**Design visually. Generate XAML. Continue developing in Visual Studio.**