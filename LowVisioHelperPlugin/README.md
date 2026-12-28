# Advanced Card Mark Plugin v1

An advanced plugin for Hearthstone Deck Tracker that provides multiple layout options for repositioning card marks.

## Features

- **Multiple Layout Options**: 6 different positioning layouts
- **Menu-Driven Interface**: Easy selection of layouts
- **Real-time Updates**: Positions update automatically as cards change
- **Maintains Original Settings**: Preserves scaling and opacity
- **Easy to Extend**: Simple to add new layouts

## Layout Options

- **Center**: Horizontal line in the center of the screen
- **Top Center**: Horizontal line at the top
- **Bottom Center**: Horizontal line at the bottom
- **Left Center**: Vertical line on the left side
- **Right Center**: Vertical line on the right side
- **Custom**: Customizable positioning with offset controls

## Files

- `LowVisioHelperPlugin.cs` - Main plugin code
- `LowVisioHelperPlugin.csproj` - Project file for compilation

## Installation

### Prerequisites
- Visual Studio 2019/2022 or Visual Studio Code with .NET SDK
- Hearthstone Deck Tracker source code (for references)
- .NET Framework 4.7.2 or later

### Compilation

1. **Using Visual Studio**:
   - Open `LowVisioHelperPlugin.csproj` in Visual Studio
   - Build the project (Ctrl+Shift+B)
   - The DLL will be created in `bin\Debug\` folder

2. **Using Command Line**:
   ```bash
   dotnet build LowVisioHelperPlugin.csproj
   ```

### Installation into HDT

1. **Copy the compiled DLL** to your HDT Plugins folder:
   - `%AppData%\HearthstoneDeckTracker\Plugins\` or
   - `[HDT Installation Folder]\Plugins\`

2. **Enable the plugin** in HDT:
   - Start Hearthstone Deck Tracker
   - Go to Options → Tracker → Plugins
   - Check the box next to "Advanced Card Mark Plugin"
   - Click OK

## Usage

1. **Enable the plugin** in HDT settings
2. **Access via Plugins menu** in HDT
3. **Use Layout Options** to choose positioning:
   - Center: Default horizontal center layout
   - Top Center: Positions at top of screen
   - Bottom Center: Positions at bottom of screen
   - Left Center: Vertical layout on left side
   - Right Center: Vertical layout on right side
   - Custom: Uses custom offset positioning
4. **Click "Toggle Positioning"** to enable/disable

## Voice readout

Press **F8** during a match to hear the opponent's health (including armor) and the number of cards left in their deck. It uses the Windows built-in voice (pt-BR if installed).

Note: official HDT releases stopped loading plugins on November 30th, 2026. This plugin needs a build of HDT that still supports them.

## How It Works

The plugin:
- Accesses the overlay window through HDT's API
- Uses reflection to get the card marks list
- Calculates positions based on selected layout
- Updates positions every 100ms when enabled
- Restores original positions when disabled

## Customization

### Modifying Positions

You can customize the positioning by editing these parameters in the code:

```csharp
double cardMarkWidth = 36;  // Width in pixels
double cardMarkHeight = 34; // Height in pixels
double spacing = 10;        // Space between marks
```

### Adding New Layouts

To add a new layout:

1. **Add to the enum**:
```csharp
public enum CardMarkLayout
{
    Center,
    TopCenter,
    BottomCenter,
    LeftCenter,
    RightCenter,
    Custom,
    YourNewLayout  // Add here
}
```

2. **Add menu item**:
```csharp
var newLayoutItem = new MenuItem("Your New Layout");
newLayoutItem.Click += (s, e) => SetLayout(CardMarkLayout.YourNewLayout);
layoutMenu.Items.Add(newLayoutItem);
```

3. **Add positioning logic** in `CalculatePositions()`:
```csharp
case CardMarkLayout.YourNewLayout:
    // Your positioning logic here
    break;
```

## Troubleshooting

### Common Issues

1. **Plugin not loading**:
   - Check that all required DLLs are referenced
   - Ensure .NET Framework 4.7.2 is installed
   - Check HDT logs for error messages

2. **Card marks not moving**:
   - Verify the plugin is enabled in HDT settings
   - Check that the overlay is visible
   - Ensure a game is running and HDT is tracking

3. **Layout not changing**:
   - Make sure you've selected a layout from the menu
   - Check that the plugin is enabled

### Debug Information

Add debug output to troubleshoot:
```csharp
System.Diagnostics.Debug.WriteLine($"Repositioning {cardMarks.Count} card marks to {_currentLayout}");
```

Check HDT logs for error messages and debug output.

## Advanced Features

### Dynamic Positioning

You can make positioning respond to game state:

```csharp
// Position based on game mode
if (Core.Game.IsBattlegroundsMatch)
{
    // Different positioning for Battlegrounds
}
else
{
    // Standard positioning for constructed
}
```

## License

This plugin is provided as-is for educational and personal use. Feel free to modify and distribute according to your needs. 