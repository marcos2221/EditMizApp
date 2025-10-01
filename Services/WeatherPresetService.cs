using System;
using System.Collections.Generic;
using System.Linq;
using EditMizApp.Models;

namespace EditMizApp.Services
{
    /// <summary>
    /// Service for managing weather presets
    /// </summary>
    public static class WeatherPresetService
    {
        private static readonly List<WeatherPreset> _presets;
        private static readonly Dictionary<string, WeatherPreset> _internalNameToPreset;
        private static readonly Dictionary<string, WeatherPreset> _displayNameToPreset;

        static WeatherPresetService()
        {
            _presets = InitializePresets();
            _internalNameToPreset = _presets.ToDictionary(p => p.InternalName, p => p);
            _displayNameToPreset = _presets.ToDictionary(p => p.DisplayName, p => p);
        }

        /// <summary>
        /// Gets all available weather presets
        /// </summary>
        public static List<WeatherPreset> GetAllPresets()
        {
            return new List<WeatherPreset>(_presets);
        }

        /// <summary>
        /// Gets a preset by its internal name (e.g., "Preset1")
        /// </summary>
        public static WeatherPreset GetPresetByInternalName(string internalName)
        {
            return _internalNameToPreset.TryGetValue(internalName, out var preset) ? preset : null;
        }

        /// <summary>
        /// Gets a preset by its display name (e.g., "Light Scattered 1")
        /// </summary>
        public static WeatherPreset GetPresetByDisplayName(string displayName)
        {
            return _displayNameToPreset.TryGetValue(displayName, out var preset) ? preset : null;
        }

        /// <summary>
        /// Gets the "Nothing" preset
        /// </summary>
        public static WeatherPreset GetNothingPreset()
        {
            return GetPresetByDisplayName("Nothing");
        }

        /// <summary>
        /// Initializes all weather presets with their constraints
        /// </summary>
        private static List<WeatherPreset> InitializePresets()
        {
            return new List<WeatherPreset>
            {
                // Nothing preset
                new WeatherPreset("Nothing", "", 984, 16404),

                // Light Scattered presets
                new WeatherPreset("Light Scattered 1", "Preset1", 2756, 13780),
                new WeatherPreset("Light Scattered 2", "Preset2", 4134, 8268),

                // High Scattered presets
                new WeatherPreset("High Scattered 1", "Preset3", 2756, 8268),
                new WeatherPreset("High Scattered 2", "Preset4", 4134, 8268),
                new WeatherPreset("High Scattered 3", "Preset8", 12402, 17913),

                // Scattered presets
                new WeatherPreset("Scattered 1", "Preset5", 4134, 15157),
                new WeatherPreset("Scattered 2", "Preset6", 4134, 13780),
                new WeatherPreset("Scattered 3", "Preset7", 5512, 16535),
                new WeatherPreset("Scattered 4", "Preset9", 5512, 12402),
                new WeatherPreset("Scattered 5", "Preset10", 4134, 13780),
                new WeatherPreset("Scattered 6", "Preset11", 8268, 17913),
                new WeatherPreset("Scattered 7", "Preset12", 5512, 11024),

                // Broken presets
                new WeatherPreset("Broken 1", "Preset13", 5512, 11024),
                new WeatherPreset("Broken 2", "Preset14", 5512, 11024),
                new WeatherPreset("Broken 3", "Preset15", 2756, 16535),
                new WeatherPreset("Broken 4", "Preset16", 4134, 16535),
                new WeatherPreset("Broken 5", "Preset17", 0, 8268),
                new WeatherPreset("Broken 6", "Preset18", 0, 12402),
                new WeatherPreset("Broken 7", "Preset19", 0, 9646),
                new WeatherPreset("Broken 8", "Preset20", 0, 12402),

                // Overcast presets
                new WeatherPreset("Overcast 1", "Preset21", 4134, 13780),
                new WeatherPreset("Overcast 2", "Preset22", 1378, 13780),
                new WeatherPreset("Overcast 3", "Preset23", 2756, 11024),
                new WeatherPreset("Overcast 4", "Preset24", 1378, 8268),
                new WeatherPreset("Overcast 5", "Preset25", 1378, 11024),
                new WeatherPreset("Overcast 6", "Preset26", 1378, 9646),
                new WeatherPreset("Overcast 7", "Preset27", 1378, 8268),

                // Overcast And Rain presets
                new WeatherPreset("Overcast And Rain 1", "RainyPreset1", 1378, 9646),
                new WeatherPreset("Overcast And Rain 2", "RainyPreset2", 2756, 8268),
                new WeatherPreset("Overcast And Rain 3", "RainyPreset3", 2756, 8268),

                // Light Rain presets
                new WeatherPreset("Light Rain 1", "RainyPreset4", 4134, 13780),
                new WeatherPreset("Light Rain 2", "RainyPreset5", 4134, 8268),
                new WeatherPreset("Light Rain 3", "RainyPreset6", 4134, 9646),
                new WeatherPreset("Light Rain 4", "NEWRAINPRESET4", 2756, 13780)
            };
        }
    }
}
