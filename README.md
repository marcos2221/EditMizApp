# DCS Mission Editor

A Windows desktop application for editing DCS World mission files (.miz) with a user-friendly interface.

## Features

- **Mission Information Editing**
  - Edit mission name, date, and time
  - Modify mission briefing text
  - Configure mission options (turbulence, wind)

- **Weather Configuration**
  - Visual weather presets with descriptions
  - Detailed weather parameter adjustment
  - Real-time preview of weather settings

- **File Operations**
  - Open existing .miz files
  - Save changes back to the original file
  - Save as a new mission file
  - Automatic zip/unzip handling

## Requirements

- Windows 10 or later
- .NET Framework 4.7.2 or later
- DCS World mission files (.miz format)

## Installation

1. Build the project in Visual Studio 2019 or later
2. Run `EditMizApp.exe` from the output directory
3. No additional installation required

## Usage

### Opening a Mission
1. Click **File > Open Mission** or press `Ctrl+O`
2. Select a .miz file from your DCS World missions folder
3. The application will extract and load the mission data

### Editing Mission Information
- **Mission Name**: Type a new name in the Mission Name field
- **Date & Time**: Use the date picker and time sliders to set mission start time
- **Briefing**: Edit the mission briefing in the text area

### Configuring Weather
1. **Select a Preset**: Choose from the visual weather presets on the right
2. **Apply Preset**: Click "Apply Selected Preset" to set weather parameters
3. **Fine-tune**: Adjust individual weather parameters using the sliders

### Mission Options
- **Turbulence**: Enable and adjust turbulence level (0-100%)
- **Wind**: Enable and configure wind speed and direction

### Saving Changes
- **Save**: Click **File > Save Mission** or press `Ctrl+S` to overwrite the original file
- **Save As**: Click **File > Save Mission As** or press `Ctrl+Shift+S` to create a new file

## Weather Presets

The application includes several predefined weather presets:

- **Clear**: Excellent visibility, no clouds
- **Few Clouds**: Light scattered clouds
- **Scattered Clouds**: Moderate cloud coverage
- **Broken Clouds**: Heavy cloud coverage
- **Overcast**: Complete cloud coverage
- **Foggy**: Low visibility due to fog
- **Stormy**: Heavy weather with low clouds

## Technical Details

### Architecture
- **Framework**: WPF (.NET Framework 4.7.2)
- **Pattern**: MVVM (Model-View-ViewModel)
- **File Handling**: Automatic zip/unzip of .miz files
- **Parsing**: Custom Lua file parser for mission data

### File Structure
```
EditMizApp/
├── Models/           # Data models (MissionData, WeatherData)
├── Services/         # Business logic (MissionFileService, ZipService)
├── ViewModels/       # ViewModels for MVVM pattern
├── Views/            # WPF UI definitions
├── Images/           # Weather preset images (to be added)
└── Properties/       # Application properties
```

### Mission File Format
DCS World mission files (.miz) are ZIP archives containing:
- `mission`: Main mission file in Lua format
- `options`: Mission options file (optional)
- Other assets and resources

## Development

### Building the Project
1. Open `EditMizApp.csproj` in Visual Studio
2. Restore NuGet packages
3. Build the solution (Ctrl+Shift+B)

### Dependencies
- **Newtonsoft.Json**: For JSON serialization (if needed for future features)
- **System.IO.Compression**: For zip/unzip operations

### Adding Weather Images
1. Create 32x32 pixel images for each weather preset
2. Save them in the `Images/` folder with these names:
   - `weather_clear.png`
   - `weather_few_clouds.png`
   - `weather_scattered.png`
   - `weather_broken.png`
   - `weather_overcast.png`
   - `weather_foggy.png`
   - `weather_stormy.png`

## Troubleshooting

### Common Issues

**"Mission file not found"**
- Ensure the file has a .miz extension
- Check that the file isn't corrupted

**"Failed to extract mission file"**
- The .miz file might be corrupted
- Try opening it with a different mission editor first

**"Error saving mission file"**
- Ensure you have write permissions to the target directory
- Check that the target drive has sufficient space

**Weather images not displaying**
- Ensure image files are in the correct location (`Images/` folder)
- Check that image files are valid PNG format
- Images should be 32x32 pixels for best results

## License

This project is provided as-is for educational and personal use.

## Contributing

Feel free to submit issues and enhancement requests!
