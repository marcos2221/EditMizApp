# DCS Mission Editor v1.0.0

A Windows desktop application for editing DCS World mission files (.miz) with an intuitive user interface.

## 🎯 Features

### Mission Information Editing
- ✈️ Edit mission name, date, and time
- 📝 Modify mission briefing text
- 🌪️ Configure turbulence settings
- 💨 Adjust wind speed and direction

### Weather Configuration
- 🌤️ Visual weather presets with descriptions
- ⚙️ Detailed weather parameter adjustment
- 👁️ Real-time preview of weather settings
- 7 predefined weather presets (Clear, Few Clouds, Scattered, Broken, Overcast, Foggy, Stormy)

### File Operations
- 📂 Open existing .miz files
- 💾 Save changes back to the original file
- 📋 Save as a new mission file
- 🗜️ Automatic zip/unzip handling

## 📥 Installation

1. Download `EditMizApp.exe` from the assets below
2. Run the executable - no installation required!
3. Start editing your DCS mission files

## ⚙️ Requirements

- **OS**: Windows 10 or later
- **.NET Framework**: 4.7.2 or later (usually pre-installed on Windows 10/11)
- **DCS World**: Any version with .miz mission files

## 🚀 Quick Start

1. Launch `EditMizApp.exe`
2. Click **File > Open Mission** (or press `Ctrl+O`)
3. Select your .miz file
4. Make your edits
5. Click **File > Save Mission** (or press `Ctrl+S`)

## 📝 Usage Tips

- **Weather Presets**: Click on any weather preset card and then "Apply Selected Preset" to quickly configure weather
- **Fine-tuning**: After applying a preset, you can adjust individual parameters using the sliders
- **Turbulence**: Enable turbulence and adjust intensity from 0-100%
- **Date/Time**: Use the date picker and time sliders for precise mission timing

## 🏗️ Technical Details

- **Framework**: WPF (.NET Framework 4.7.2)
- **Architecture**: MVVM pattern
- **File Format**: Handles DCS World .miz files (ZIP archives containing Lua mission data)

## 🐛 Known Issues

None reported yet! Please submit issues if you encounter any problems.

## 📄 License

This project is provided as-is for educational and personal use.

---

**Feedback & Issues**: Please report any bugs or feature requests on the [Issues](https://github.com/marcos2221/EditMizApp/issues) page.

