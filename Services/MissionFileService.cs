using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using EditMizApp.Models;

namespace EditMizApp.Services
{
    /// <summary>
    /// Service for parsing and editing DCS World mission files
    /// </summary>
    public class MissionFileService
    {
        private readonly List<string> _missionLines;
        private readonly List<string> _optionsLines;
        private readonly List<string> _dictionaryLines;
        private readonly string _extractedDirectory;

        public MissionFileService(string extractedDirectory)
        {
            _extractedDirectory = extractedDirectory ?? throw new ArgumentNullException(nameof(extractedDirectory));
            
            string missionFilePath = ZipService.GetMissionFilePath(extractedDirectory);
            _missionLines = File.ReadAllLines(missionFilePath).ToList();

            string optionsFilePath = ZipService.GetOptionsFilePath(extractedDirectory);
            _optionsLines = optionsFilePath != null ? File.ReadAllLines(optionsFilePath).ToList() : new List<string>();

            string dictionaryFilePath = ZipService.GetDictionaryFilePath(extractedDirectory);
            if (dictionaryFilePath != null)
            {
                // Read preserving original line endings (LF only)
                string dictionaryContent = File.ReadAllText(dictionaryFilePath);
                _dictionaryLines = dictionaryContent.Split('\n').ToList();
            }
            else
            {
                _dictionaryLines = new List<string>();
            }

            // Run turbulence conversion tests on startup
            RunTurbulenceConversionTests();
        }

        /// <summary>
        /// Runs turbulence conversion tests and logs results
        /// </summary>
        private void RunTurbulenceConversionTests()
        {
            System.Diagnostics.Debug.WriteLine("=== Running Turbulence Conversion Tests ===");
            
            bool testsPassed = TurbulenceConverter.RunConversionTests();
            System.Diagnostics.Debug.WriteLine($"Turbulence conversion tests passed: {testsPassed}");
            
            // Log lookup table for reference
            System.Diagnostics.Debug.WriteLine(TurbulenceConverter.GetLookupTable());
            
            System.Diagnostics.Debug.WriteLine("=== End Turbulence Conversion Tests ===");
        }

        /// <summary>
        /// Parses mission data from the mission file
        /// </summary>
        /// <returns>MissionData object with parsed information</returns>
        public MissionData ParseMissionData()
        {
            var missionData = new MissionData();

            // Parse mission name
            missionData.MissionName = ExtractMissionName();

            // Parse mission date and time
            var (date, hour, minute) = ExtractMissionDateTime();
            missionData.MissionDate = date;
            missionData.MissionHour = hour;
            missionData.MissionMinute = minute;

            // Parse briefing components
            var (situation, blueTask, redTask, neutralTask) = ExtractBriefing();
            missionData.Situation = situation;
            missionData.BlueTask = blueTask;
            missionData.RedTask = redTask;
            missionData.NeutralTask = neutralTask;

            // Parse weather data
            missionData.Weather = ExtractWeatherData();

            // Parse mission options
            missionData.Options = ExtractMissionOptions();

            return missionData;
        }

        /// <summary>
        /// Updates the mission file with new data
        /// </summary>
        /// <param name="missionData">Updated mission data</param>
        public void UpdateMissionData(MissionData missionData)
        {
            if (missionData == null)
                throw new ArgumentNullException(nameof(missionData));

            UpdateMissionName(missionData.MissionName);
            UpdateMissionDateTime(missionData.MissionDate, missionData.MissionHour, missionData.MissionMinute);
            UpdateBriefing(missionData.Situation, missionData.BlueTask, missionData.RedTask, missionData.NeutralTask);
            UpdateWeatherData(missionData.Weather);
            UpdateMissionOptions(missionData.Options);

            // Save the updated files
            SaveMissionFile();
            SaveOptionsFile();
            SaveDictionaryFile();
        }

        private string ExtractMissionName()
        {
            // Look for sortie key in mission file
            var sortiePattern = @"\[\""sortie\""\]\s*=\s*\""([^\""]+)\""";
            var sortieMatch = FindPatternMatch(_missionLines, sortiePattern);
            
            if (sortieMatch != null && sortieMatch.Groups.Count > 1)
            {
                string sortieKey = sortieMatch.Groups[1].Value;
                // Look up the actual value in dictionary
                return GetDictionaryValue(sortieKey) ?? "Unknown Mission";
            }
            
            return "Unknown Mission";
        }

        private (DateTime date, int hour, int minute) ExtractMissionDateTime()
        {
            // Extract date - DCS format: ["Year"] = 2016, ["Day"] = 21, ["Month"] = 6
            var date = DateTime.Now;
            
            // Try to extract year, month, day using the actual DCS format
            var yearPattern = @"\[\""Year\""\]\s*=\s*(\d+)";
            var monthPattern = @"\[\""Month\""\]\s*=\s*(\d+)";
            var dayPattern = @"\[\""Day\""\]\s*=\s*(\d+)";
            
            var yearMatch = FindPatternMatch(_missionLines, yearPattern);
            var monthMatch = FindPatternMatch(_missionLines, monthPattern);
            var dayMatch = FindPatternMatch(_missionLines, dayPattern);
            
            if (yearMatch != null && monthMatch != null && dayMatch != null)
            {
                try
                {
                    var year = int.Parse(yearMatch.Groups[1].Value);
                    var month = int.Parse(monthMatch.Groups[1].Value);
                    var day = int.Parse(dayMatch.Groups[1].Value);
                    date = new DateTime(year, month, day);
                }
                catch
                {
                    date = DateTime.Now;
                }
            }

            // Extract time - try multiple patterns
            // DCS stores time in SECONDS, not minutes
            var timePattern = @"\[\""start_time\""\]\s*=\s*(\d+)";
            var timeMatch = FindPatternMatch(_missionLines, timePattern);
            var hour = 12;
            var minute = 0;

            if (timeMatch != null && int.TryParse(timeMatch.Groups[1].Value, out int totalSeconds))
            {
                // Convert seconds to hours and minutes
                hour = totalSeconds / 3600;  // 3600 seconds = 1 hour
                minute = (totalSeconds % 3600) / 60;  // Remaining seconds converted to minutes
                
                // Debug output
                System.Diagnostics.Debug.WriteLine($"ExtractMissionDateTime: totalSeconds={totalSeconds}, hour={hour}, minute={minute}");
            }
            else
            {
                // Try alternative pattern
                timePattern = @"start_time\s*=\s*(\d+)";
                timeMatch = FindPatternMatch(_missionLines, timePattern);
                if (timeMatch != null && int.TryParse(timeMatch.Groups[1].Value, out totalSeconds))
                {
                    // Convert seconds to hours and minutes
                    hour = totalSeconds / 3600;  // 3600 seconds = 1 hour
                    minute = (totalSeconds % 3600) / 60;  // Remaining seconds converted to minutes
                }
            }

            return (date, hour, minute);
        }

        private (string situation, string blueTask, string redTask, string neutralTask) ExtractBriefing()
        {
            string situation = "";
            string blueTask = "";
            string redTask = "";
            string neutralTask = "";

            // Extract situation (descriptionText)
            var situationPattern = @"\[\""descriptionText\""\]\s*=\s*\""([^\""]+)\""";
            var situationMatch = FindPatternMatch(_missionLines, situationPattern);
            if (situationMatch != null && situationMatch.Groups.Count > 1)
            {
                situation = GetDictionaryValue(situationMatch.Groups[1].Value) ?? "";
            }

            // Extract blue task
            var blueTaskPattern = @"\[\""descriptionBlueTask\""\]\s*=\s*\""([^\""]+)\""";
            var blueTaskMatch = FindPatternMatch(_missionLines, blueTaskPattern);
            if (blueTaskMatch != null && blueTaskMatch.Groups.Count > 1)
            {
                blueTask = GetDictionaryValue(blueTaskMatch.Groups[1].Value) ?? "";
            }

            // Extract red task
            var redTaskPattern = @"\[\""descriptionRedTask\""\]\s*=\s*\""([^\""]+)\""";
            var redTaskMatch = FindPatternMatch(_missionLines, redTaskPattern);
            if (redTaskMatch != null && redTaskMatch.Groups.Count > 1)
            {
                redTask = GetDictionaryValue(redTaskMatch.Groups[1].Value) ?? "";
            }

            // Extract neutral task
            var neutralTaskPattern = @"\[\""descriptionNeutralsTask\""\]\s*=\s*\""([^\""]+)\""";
            var neutralTaskMatch = FindPatternMatch(_missionLines, neutralTaskPattern);
            if (neutralTaskMatch != null && neutralTaskMatch.Groups.Count > 1)
            {
                neutralTask = GetDictionaryValue(neutralTaskMatch.Groups[1].Value) ?? "";
            }

            return (situation, blueTask, redTask, neutralTask);
        }

        private WeatherData ExtractWeatherData()
        {
            var weatherData = new WeatherData();

            // Extract weather preset from clouds section
            var presetPattern = @"\[\""clouds\""\]\s*=\s*\{[^}]*\[\""preset\""\]\s*=\s*\""([^\""]*)\""";
            var presetMatch = FindPatternMatch(_missionLines, presetPattern);
            
            WeatherPreset selectedPreset = null;
            if (presetMatch != null && presetMatch.Groups.Count > 1)
            {
                string presetName = presetMatch.Groups[1].Value;
                if (!string.IsNullOrEmpty(presetName))
                {
                    selectedPreset = WeatherPresetService.GetPresetByInternalName(presetName);
                }
            }
            
            // If no preset found or preset not recognized, use "Nothing"
            if (selectedPreset == null)
            {
                selectedPreset = WeatherPresetService.GetNothingPreset();
            }
            
            weatherData.Preset = selectedPreset;

            // Extract cloud density
            var cloudDensityPattern = @"\[\""clouds\""\]\s*=\s*\{[^}]*\[\""density\""\]\s*=\s*(\d+)";
            var cloudDensityMatch = FindPatternMatch(_missionLines, cloudDensityPattern);
            if (cloudDensityMatch != null && int.TryParse(cloudDensityMatch.Groups[1].Value, out int cloudDensity))
            {
                weatherData.CloudDensity = cloudDensity;
            }

            // Extract cloud base (convert from meters to feet)
            var basePattern = @"\[\""clouds\""\]\s*=\s*\{[^}]*\[\""base\""\]\s*=\s*(\d+)";
            var baseMatch = FindPatternMatch(_missionLines, basePattern);
            if (baseMatch != null && int.TryParse(baseMatch.Groups[1].Value, out int cloudBaseMeters))
            {
                // Convert meters to feet
                weatherData.CloudBaseFeet = WeatherPreset.MetersToFeet(cloudBaseMeters);
            }

            // Extract cloud thickness (convert from meters to feet)
            var thicknessPattern = @"\[\""clouds\""\]\s*=\s*\{[^}]*\[\""thickness\""\]\s*=\s*(\d+)";
            var thicknessMatch = FindPatternMatch(_missionLines, thicknessPattern);
            if (thicknessMatch != null && int.TryParse(thicknessMatch.Groups[1].Value, out int cloudThicknessMeters))
            {
                // Convert meters to feet
                weatherData.CloudThicknessFeet = WeatherPreset.MetersToFeet(cloudThicknessMeters);
            }

            // Extract precipitation
            var precipitationPattern = @"\[\""clouds\""\]\s*=\s*\{[^}]*\[\""iprecptns\""\]\s*=\s*(\d+)";
            var precipitationMatch = FindPatternMatch(_missionLines, precipitationPattern);
            if (precipitationMatch != null && int.TryParse(precipitationMatch.Groups[1].Value, out int precipitation))
            {
                weatherData.Precipitation = precipitation;
            }

            // Extract temperature
            var tempPattern = @"\[\""season\""\]\s*=\s*\{[^}]*\[\""temperature\""\]\s*=\s*(\d+)";
            var tempMatch = FindPatternMatch(_missionLines, tempPattern);
            if (tempMatch != null && int.TryParse(tempMatch.Groups[1].Value, out int temperature))
            {
                weatherData.Temperature = temperature;
            }

            // Extract pressure
            var pressurePattern = @"\[\""qnh\""\]\s*=\s*(\d+)";
            var pressureMatch = FindPatternMatch(_missionLines, pressurePattern);
            if (pressureMatch != null && int.TryParse(pressureMatch.Groups[1].Value, out int pressure))
            {
                weatherData.Pressure = pressure;
            }

            // Extract visibility
            var visibilityPattern = @"\[\""visibility\""\]\s*=\s*\{[^}]*\[\""distance\""\]\s*=\s*(\d+)";
            var visibilityMatch = FindPatternMatch(_missionLines, visibilityPattern);
            if (visibilityMatch != null && int.TryParse(visibilityMatch.Groups[1].Value, out int visibility))
            {
                weatherData.Visibility = visibility;
            }

            return weatherData;
        }


        private MissionOptions ExtractMissionOptions()
        {
            var options = new MissionOptions();

            // Extract turbulence from mission file (groundTurbulence in weather section)
            var turbulencePattern = @"\[\""groundTurbulence\""\]\s*=\s*(\d+(?:\.\d+)?)";
            var turbulenceMatch = FindPatternMatch(_missionLines, turbulencePattern);
            if (turbulenceMatch != null && double.TryParse(turbulenceMatch.Groups[1].Value, out double savedTurbulence))
            {
                // Convert from DCS mission file format to knots for UI display
                options.Turbulence = TurbulenceConverter.KnotsFromSaved(savedTurbulence);
                System.Diagnostics.Debug.WriteLine($"ExtractMissionOptions: savedTurbulence={savedTurbulence}, convertedToKnots={options.Turbulence}");
            }

            // Extract wind data from mission file (not options file)
            ExtractWindDataForOptions(options);

            return options;
        }

        private void ExtractWindDataForOptions(MissionOptions options)
        {
            // Use safe line-by-line extraction to avoid corruption
            // Extract wind at 8000m (at8000)
            ExtractWindSpeed("at8000", options.WindAt8000);
            ExtractWindDirection("at8000", options.WindAt8000);

            // Extract wind at ground level (atGround)
            ExtractWindSpeed("atGround", options.WindAtGround);
            ExtractWindDirection("atGround", options.WindAtGround);

            // Extract wind at 2000m (at2000)
            ExtractWindSpeed("at2000", options.WindAt2000);
            ExtractWindDirection("at2000", options.WindAt2000);
        }

        /// <summary>
        /// Safely extracts wind speed for a specific altitude using line-by-line search
        /// </summary>
        private void ExtractWindSpeed(string altitude, WindData windData)
        {
            bool inAltitudeBlock = false;
            bool inWindBlock = false;
            
            for (int i = 0; i < _missionLines.Count; i++)
            {
                var line = _missionLines[i];
                
                // Check if we're entering the wind block
                if (line.Contains("[\"wind\"]") && line.Contains("="))
                {
                    inWindBlock = true;
                    System.Diagnostics.Debug.WriteLine($"Entering wind block: '{line}'");
                    continue;
                }
                
                // Check if we're entering the altitude block
                if (inWindBlock && line.Contains($"[\"{altitude}\"]") && line.Contains("="))
                {
                    inAltitudeBlock = true;
                    System.Diagnostics.Debug.WriteLine($"Entering {altitude} block: '{line}'");
                    continue;
                }
                
                // Check if we're exiting the altitude block
                if (inAltitudeBlock && line.Contains("}") && !line.Contains("["))
                {
                    System.Diagnostics.Debug.WriteLine($"Exiting {altitude} block: '{line}'");
                    break;
                }
                
                // Look for speed within the altitude block
                if (inAltitudeBlock && line.Contains("[\"speed\"]"))
                {
                    System.Diagnostics.Debug.WriteLine($"Found wind speed line for {altitude}: '{line}'");
                    
                    // Extract the number from this line - look for the pattern ["speed"] = number
                    var speedPattern = @"\[\""speed\""\]\s*=\s*(\d+(?:\.\d+)?)";
                    var speedMatch = System.Text.RegularExpressions.Regex.Match(line, speedPattern);
                    if (speedMatch.Success && double.TryParse(speedMatch.Groups[1].Value, out double speedMs))
                    {
                        // Convert m/s to knots (1 m/s = 1.94384 knots)
                        windData.Speed = speedMs * 1.94384;
                        System.Diagnostics.Debug.WriteLine($"Extracted wind speed: {altitude} {speedMs:F4}m/s -> {windData.Speed:F2}kt");
                        break;
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to parse speed from line: '{line}'");
                    }
                }
            }
        }

        /// <summary>
        /// Safely extracts wind direction for a specific altitude using line-by-line search
        /// </summary>
        private void ExtractWindDirection(string altitude, WindData windData)
        {
            bool inAltitudeBlock = false;
            bool inWindBlock = false;
            
            for (int i = 0; i < _missionLines.Count; i++)
            {
                var line = _missionLines[i];
                
                // Check if we're entering the wind block
                if (line.Contains("[\"wind\"]") && line.Contains("="))
                {
                    inWindBlock = true;
                    System.Diagnostics.Debug.WriteLine($"Entering wind block for direction: '{line}'");
                    continue;
                }
                
                // Check if we're entering the altitude block
                if (inWindBlock && line.Contains($"[\"{altitude}\"]") && line.Contains("="))
                {
                    inAltitudeBlock = true;
                    System.Diagnostics.Debug.WriteLine($"Entering {altitude} block for direction: '{line}'");
                    continue;
                }
                
                // Check if we're exiting the altitude block
                if (inAltitudeBlock && line.Contains("}") && !line.Contains("["))
                {
                    System.Diagnostics.Debug.WriteLine($"Exiting {altitude} block for direction: '{line}'");
                    break;
                }
                
                // Look for direction within the altitude block
                if (inAltitudeBlock && line.Contains("[\"dir\"]"))
                {
                    System.Diagnostics.Debug.WriteLine($"Found wind direction line for {altitude}: '{line}'");
                    
                    // Extract the number from this line - look for the pattern ["dir"] = number
                    var dirPattern = @"\[\""dir\""\]\s*=\s*(\d+(?:\.\d+)?)";
                    var dirMatch = System.Text.RegularExpressions.Regex.Match(line, dirPattern);
                    if (dirMatch.Success && double.TryParse(dirMatch.Groups[1].Value, out double direction))
                    {
                        windData.Direction = direction;
                        System.Diagnostics.Debug.WriteLine($"Extracted wind direction: {altitude} {direction:F1}°");
                        break;
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to parse direction from line: '{line}'");
                    }
                }
            }
        }

        private void UpdateMissionName(string missionName)
        {
            // Mission name is stored in dictionary via sortie key
            // Find the sortie key in the mission file first
            var sortiePattern = @"\[\""sortie\""\]\s*=\s*\""([^\""]+)\""";
            var sortieMatch = FindPatternMatch(_missionLines, sortiePattern);
            
            if (sortieMatch != null && sortieMatch.Groups.Count > 1)
            {
                string sortieKey = sortieMatch.Groups[1].Value;
                // Update the dictionary value for the sortie key
                SetDictionaryValue(sortieKey, missionName);
            }
        }

        private void UpdateMissionDateTime(DateTime date, int hour, int minute)
        {
            // Convert hours and minutes back to seconds for DCS format
            var totalSeconds = hour * 3600 + minute * 60;
            
            // Debug output
            System.Diagnostics.Debug.WriteLine($"UpdateMissionDateTime: hour={hour}, minute={minute}, totalSeconds={totalSeconds}");
            
            // Simple and reliable approach - find the line and replace just the number
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("start_time"))
                {
                    var line = _missionLines[i];
                    System.Diagnostics.Debug.WriteLine($"Found start_time line: '{line}'");
                    
                    // Find the number in this line and replace it with the new value
                    var numberMatch = System.Text.RegularExpressions.Regex.Match(line, @"\d+");
                    if (numberMatch.Success)
                    {
                        var newLine = line.Replace(numberMatch.Value, totalSeconds.ToString());
                        _missionLines[i] = newLine;
                        System.Diagnostics.Debug.WriteLine($"Simple replacement: '{line}' -> '{newLine}'");
                        break;
                    }
                }
            }

            // Update date in DCS format, preserving indentation and only if values changed
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"Year\"]"))
                {
                    // Extract current value and compare
                    var currentLine = _missionLines[i];
                    var match = Regex.Match(currentLine, @"\[\""Year\""\]\s*=\s*(\d+)");
                    if (match.Success && int.Parse(match.Groups[1].Value) != date.Year)
                    {
                        // Preserve indentation by keeping everything before the value
                        var indentMatch = Regex.Match(currentLine, @"^(\s*\[\""Year\""\]\s*=\s*)\d+");
                        if (indentMatch.Success)
                        {
                            _missionLines[i] = indentMatch.Groups[1].Value + date.Year + ",";
                        }
                    }
                }
                else if (_missionLines[i].Contains("[\"Month\"]"))
                {
                    var currentLine = _missionLines[i];
                    var match = Regex.Match(currentLine, @"\[\""Month\""\]\s*=\s*(\d+)");
                    if (match.Success && int.Parse(match.Groups[1].Value) != date.Month)
                    {
                        var indentMatch = Regex.Match(currentLine, @"^(\s*\[\""Month\""\]\s*=\s*)\d+");
                        if (indentMatch.Success)
                        {
                            _missionLines[i] = indentMatch.Groups[1].Value + date.Month + ",";
                        }
                    }
                }
                else if (_missionLines[i].Contains("[\"Day\"]"))
                {
                    var currentLine = _missionLines[i];
                    var match = Regex.Match(currentLine, @"\[\""Day\""\]\s*=\s*(\d+)");
                    if (match.Success && int.Parse(match.Groups[1].Value) != date.Day)
                    {
                        var indentMatch = Regex.Match(currentLine, @"^(\s*\[\""Day\""\]\s*=\s*)\d+");
                        if (indentMatch.Success)
                        {
                            _missionLines[i] = indentMatch.Groups[1].Value + date.Day + ",";
                        }
                    }
                }
            }
        }

        private void UpdateBriefing(string situation, string blueTask, string redTask, string neutralTask)
        {
            // Update dictionary values for briefing components
            SetDictionaryValue("DictKey_descriptionText_1", situation);
            SetDictionaryValue("DictKey_descriptionBlueTask_3", blueTask);
            SetDictionaryValue("DictKey_descriptionRedTask_2", redTask);
            SetDictionaryValue("DictKey_descriptionNeutralsTask_4", neutralTask);
        }

        private void UpdateWeatherData(WeatherData weatherData)
        {
            // Update cloud density
            UpdateCloudDensity(weatherData.CloudDensity);

            // Update cloud base (convert from feet to meters)
            var cloudBaseMeters = (int)(weatherData.CloudBaseFeet * 0.3048);
            UpdateCloudBase(cloudBaseMeters);

            // Update cloud thickness (convert from feet to meters)
            var cloudThicknessMeters = (int)(weatherData.CloudThicknessFeet * 0.3048);
            UpdateCloudThickness(cloudThicknessMeters);

            // Update precipitation
            UpdatePrecipitation(weatherData.Precipitation);

            // Update weather preset
            if (weatherData.Preset != null)
            {
                UpdateWeatherPreset(weatherData.Preset.InternalName);
            }

            // Update temperature
            UpdateTemperature((int)weatherData.Temperature);

            // Update pressure
            UpdatePressure((int)weatherData.Pressure);

            // Update visibility
            UpdateVisibility((int)weatherData.Visibility);
        }

        private void UpdateCloudDensity(int density)
        {
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"density\"]"))
                {
                    var densityPattern = @"(\[\""density\""\]\s*=\s*)(\d+)(\s*,?)";
                    var match = Regex.Match(_missionLines[i], densityPattern);
                    if (match.Success)
                    {
                        _missionLines[i] = match.Groups[1].Value + density + match.Groups[3].Value;
                        break;
                    }
                }
            }
        }

        private void UpdateCloudBase(int baseMeters)
        {
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"base\"]"))
                {
                    var basePattern = @"(\[\""base\""\]\s*=\s*)(\d+)(\s*,?)";
                    var match = Regex.Match(_missionLines[i], basePattern);
                    if (match.Success)
                    {
                        _missionLines[i] = match.Groups[1].Value + baseMeters + match.Groups[3].Value;
                        break;
                    }
                }
            }
        }

        private void UpdateCloudThickness(int thicknessMeters)
        {
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"thickness\"]"))
                {
                    var thicknessPattern = @"(\[\""thickness\""\]\s*=\s*)(\d+)(\s*,?)";
                    var match = Regex.Match(_missionLines[i], thicknessPattern);
                    if (match.Success)
                    {
                        _missionLines[i] = match.Groups[1].Value + thicknessMeters + match.Groups[3].Value;
                        break;
                    }
                }
            }
        }

        private void UpdatePrecipitation(int precipitation)
        {
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"iprecptns\"]"))
                {
                    var precipitationPattern = @"(\[\""iprecptns\""\]\s*=\s*)(\d+)(\s*,?)";
                    var match = Regex.Match(_missionLines[i], precipitationPattern);
                    if (match.Success)
                    {
                        _missionLines[i] = match.Groups[1].Value + precipitation + match.Groups[3].Value;
                        break;
                    }
                }
            }
        }

        private void UpdateWeatherPreset(string presetName)
        {
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"preset\"]"))
                {
                    if (string.IsNullOrEmpty(presetName))
                    {
                        // Remove the preset line entirely for "Nothing" preset
                        _missionLines.RemoveAt(i);
                    }
                    else
                    {
                        // Update or add preset
                        var presetPattern = @"(\[\""preset\""\]\s*=\s*\"")([^\""]*)(\""\s*,?)";
                        var match = Regex.Match(_missionLines[i], presetPattern);
                        if (match.Success)
                        {
                            _missionLines[i] = match.Groups[1].Value + presetName + match.Groups[3].Value;
                        }
                        else
                        {
                            // If no preset line exists, add it (this shouldn't happen in normal cases)
                            _missionLines[i] = $"[\"preset\"] = \"{presetName}\",";
                        }
                    }
                    break;
                }
            }
        }

        private void UpdateTemperature(int temperature)
        {
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"temperature\"]"))
                {
                    var tempPattern = @"(\[\""temperature\""\]\s*=\s*)(\d+)(\s*,?)";
                    var match = Regex.Match(_missionLines[i], tempPattern);
                    if (match.Success)
                    {
                        _missionLines[i] = match.Groups[1].Value + temperature + match.Groups[3].Value;
                        break;
                    }
                }
            }
        }

        private void UpdatePressure(int pressure)
        {
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"qnh\"]"))
                {
                    var pressurePattern = @"(\[\""qnh\""\]\s*=\s*)(\d+)(\s*,?)";
                    var match = Regex.Match(_missionLines[i], pressurePattern);
                    if (match.Success)
                    {
                        _missionLines[i] = match.Groups[1].Value + pressure + match.Groups[3].Value;
                        break;
                    }
                }
            }
        }

        private void UpdateVisibility(int visibility)
        {
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"distance\"]"))
                {
                    var visibilityPattern = @"(\[\""distance\""\]\s*=\s*)(\d+)(\s*,?)";
                    var match = Regex.Match(_missionLines[i], visibilityPattern);
                    if (match.Success)
                    {
                        _missionLines[i] = match.Groups[1].Value + visibility + match.Groups[3].Value;
                        break;
                    }
                }
            }
        }


        private void UpdateMissionOptions(MissionOptions options)
        {
            // Update turbulence in mission file (groundTurbulence in weather section)
            // Use a simple line-by-line approach to avoid corruption
            for (int i = 0; i < _missionLines.Count; i++)
            {
                if (_missionLines[i].Contains("[\"groundTurbulence\"]"))
                {
                    var line = _missionLines[i];
                    System.Diagnostics.Debug.WriteLine($"Found groundTurbulence line: '{line}'");
                    
                    // Convert from knots to DCS mission file format for saving
                    var savedTurbulence = TurbulenceConverter.SavedFromKnots(options.Turbulence);
                    
                    // Find the number in this line and replace it with the new value
                    var numberMatch = System.Text.RegularExpressions.Regex.Match(line, @"\d+(?:\.\d+)?");
                    if (numberMatch.Success)
                    {
                        var newLine = line.Replace(numberMatch.Value, savedTurbulence.ToString("F1"));
                        _missionLines[i] = newLine;
                        System.Diagnostics.Debug.WriteLine($"Simple replacement: knots={options.Turbulence:F1} -> saved={savedTurbulence:F1}");
                        System.Diagnostics.Debug.WriteLine($"Line: '{line}' -> '{newLine}'");
                        break;
                    }
                }
            }

            // Update wind data in mission file (not options file)
            UpdateWindDataForOptions(options);
        }

        private void UpdateWindDataForOptions(MissionOptions options)
        {
            // Use safe line-by-line approach to avoid file corruption
            // Update wind at 8000m (at8000)
            UpdateWindSpeed("at8000", options.WindAt8000.Speed);
            UpdateWindDirection("at8000", options.WindAt8000.Direction);

            // Update wind at ground level (atGround)
            UpdateWindSpeed("atGround", options.WindAtGround.Speed);
            UpdateWindDirection("atGround", options.WindAtGround.Direction);

            // Update wind at 2000m (at2000)
            UpdateWindSpeed("at2000", options.WindAt2000.Speed);
            UpdateWindDirection("at2000", options.WindAt2000.Direction);
        }

        /// <summary>
        /// Safely updates wind speed for a specific altitude using line-by-line replacement
        /// </summary>
        private void UpdateWindSpeed(string altitude, double speedKnots)
        {
            // Convert knots to m/s for saving (1 knot = 0.514444 m/s)
            var speedMs = speedKnots * 0.514444;
            bool inAltitudeBlock = false;
            bool inWindBlock = false;
            
            for (int i = 0; i < _missionLines.Count; i++)
            {
                var line = _missionLines[i];
                
                // Check if we're entering the wind block
                if (line.Contains("[\"wind\"]") && line.Contains("="))
                {
                    inWindBlock = true;
                    System.Diagnostics.Debug.WriteLine($"Entering wind block for speed update: '{line}'");
                    continue;
                }
                
                // Check if we're entering the altitude block
                if (inWindBlock && line.Contains($"[\"{altitude}\"]") && line.Contains("="))
                {
                    inAltitudeBlock = true;
                    System.Diagnostics.Debug.WriteLine($"Entering {altitude} block for speed update: '{line}'");
                    continue;
                }
                
                // Check if we're exiting the altitude block
                if (inAltitudeBlock && line.Contains("}") && !line.Contains("["))
                {
                    System.Diagnostics.Debug.WriteLine($"Exiting {altitude} block for speed update: '{line}'");
                    break;
                }
                
                // Look for speed within the altitude block
                if (inAltitudeBlock && line.Contains("[\"speed\"]"))
                {
                    System.Diagnostics.Debug.WriteLine($"Found wind speed line for {altitude}: '{line}'");
                    
                    // Use specific pattern to replace the speed value, preserving commas and indentation
                    var speedPattern = @"(\[\""speed\""\]\s*=\s*)(\d+(?:\.\d+)?)(\s*,?)";
                    var speedMatch = System.Text.RegularExpressions.Regex.Match(line, speedPattern);
                    if (speedMatch.Success)
                    {
                        var newLine = speedMatch.Groups[1].Value + speedMs.ToString("F4") + speedMatch.Groups[3].Value;
                        _missionLines[i] = newLine;
                        System.Diagnostics.Debug.WriteLine($"Wind speed update: {altitude} {speedKnots:F2}kt -> {speedMs:F4}m/s");
                        System.Diagnostics.Debug.WriteLine($"Line: '{line}' -> '{newLine}'");
                        break;
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to match speed pattern in line: '{line}'");
                    }
                }
            }
        }

        /// <summary>
        /// Safely updates wind direction for a specific altitude using line-by-line replacement
        /// </summary>
        private void UpdateWindDirection(string altitude, double direction)
        {
            bool inAltitudeBlock = false;
            bool inWindBlock = false;
            
            for (int i = 0; i < _missionLines.Count; i++)
            {
                var line = _missionLines[i];
                
                // Check if we're entering the wind block
                if (line.Contains("[\"wind\"]") && line.Contains("="))
                {
                    inWindBlock = true;
                    System.Diagnostics.Debug.WriteLine($"Entering wind block for direction update: '{line}'");
                    continue;
                }
                
                // Check if we're entering the altitude block
                if (inWindBlock && line.Contains($"[\"{altitude}\"]") && line.Contains("="))
                {
                    inAltitudeBlock = true;
                    System.Diagnostics.Debug.WriteLine($"Entering {altitude} block for direction update: '{line}'");
                    continue;
                }
                
                // Check if we're exiting the altitude block
                if (inAltitudeBlock && line.Contains("}") && !line.Contains("["))
                {
                    System.Diagnostics.Debug.WriteLine($"Exiting {altitude} block for direction update: '{line}'");
                    break;
                }
                
                // Look for direction within the altitude block
                if (inAltitudeBlock && line.Contains("[\"dir\"]"))
                {
                    System.Diagnostics.Debug.WriteLine($"Found wind direction line for {altitude}: '{line}'");
                    
                    // Use specific pattern to replace the direction value, preserving commas and indentation
                    var dirPattern = @"(\[\""dir\""\]\s*=\s*)(\d+(?:\.\d+)?)(\s*,?)";
                    var dirMatch = System.Text.RegularExpressions.Regex.Match(line, dirPattern);
                    if (dirMatch.Success)
                    {
                        var newLine = dirMatch.Groups[1].Value + direction.ToString("F0") + dirMatch.Groups[3].Value;
                        _missionLines[i] = newLine;
                        System.Diagnostics.Debug.WriteLine($"Wind direction update: {altitude} {direction:F1}°");
                        System.Diagnostics.Debug.WriteLine($"Line: '{line}' -> '{newLine}'");
                        break;
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to match direction pattern in line: '{line}'");
                    }
                }
            }
        }

        private void SaveMissionFile()
        {
            string missionFilePath = ZipService.GetMissionFilePath(_extractedDirectory);
            
            // Only fix indentation for lines that were actually modified
            var fixedLines = FixModifiedLinesIndentation(_missionLines);
            File.WriteAllLines(missionFilePath, fixedLines);
        }

        private void SaveOptionsFile()
        {
            string optionsFilePath = ZipService.GetOptionsFilePath(_extractedDirectory);
            if (optionsFilePath != null)
            {
                File.WriteAllLines(optionsFilePath, _optionsLines);
            }
        }

        /// <summary>
        /// Fixes indentation only for lines that were modified by the application
        /// This preserves the original file structure while fixing specific issues
        /// </summary>
        /// <param name="lines">The lines to fix</param>
        /// <returns>Lines with corrected indentation for modified content only</returns>
        private List<string> FixModifiedLinesIndentation(List<string> lines)
        {
            var fixedLines = new List<string>();
            
            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];
                string fixedLine = line;
                
                // Only fix lines that have obvious indentation problems
                // and preserve the original indentation structure
                
                // Fix wind data indentation - preserve existing pattern
                if (line.Contains("[\"speed\"]") || line.Contains("[\"dir\"]"))
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("[\"speed\"]") || trimmed.StartsWith("[\"dir\"]"))
                    {
                        // Get the indentation from the parent block (at8000, atGround, at2000)
                        string properIndent = GetIndentationFromParentBlock(lines, i);
                        fixedLine = properIndent + trimmed;
                    }
                }
                // Fix date/time data indentation - preserve existing pattern
                else if (line.Contains("[\"Year\"]") || line.Contains("[\"Month\"]") || line.Contains("[\"Day\"]"))
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("[\"Year\"]") || trimmed.StartsWith("[\"Month\"]") || trimmed.StartsWith("[\"Day\"]"))
                    {
                        // Get the indentation from the date block
                        string properIndent = GetIndentationFromDateBlock(lines, i);
                        fixedLine = properIndent + trimmed;
                    }
                }
                // Fix weather data indentation - preserve existing pattern
                else if (line.Contains("[\"thickness\"]") || line.Contains("[\"density\"]") || 
                         line.Contains("[\"preset\"]") || line.Contains("[\"base\"]") ||
                         line.Contains("[\"temperature\"]") || line.Contains("[\"iprecptns\"]"))
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("[\"thickness\"]") || trimmed.StartsWith("[\"density\"]") ||
                        trimmed.StartsWith("[\"preset\"]") || trimmed.StartsWith("[\"base\"]") ||
                        trimmed.StartsWith("[\"temperature\"]") || trimmed.StartsWith("[\"iprecptns\"]"))
                    {
                        // Get the indentation from the parent weather block
                        string properIndent = GetIndentationFromWeatherBlock(lines, i);
                        fixedLine = properIndent + trimmed;
                    }
                }
                
                fixedLines.Add(fixedLine);
            }
            
            return fixedLines;
        }
        
        /// <summary>
        /// Gets proper indentation for wind data by analyzing the parent block (at8000, atGround, at2000)
        /// </summary>
        private string GetIndentationFromParentBlock(List<string> lines, int currentIndex)
        {
            // Look backwards to find the parent block (at8000, atGround, at2000)
            for (int i = currentIndex; i >= 0; i--)
            {
                string line = lines[i];
                if (line.Contains("[\"at8000\"]") || line.Contains("[\"atGround\"]") || line.Contains("[\"at2000\"]"))
                {
                    // Count the indentation of the parent block
                    int indentCount = 0;
                    foreach (char c in line)
                    {
                        if (c == ' ') indentCount++;
                        else break;
                    }
                    // Wind data should be indented 4 more spaces than the parent block
                    return new string(' ', indentCount + 4);
                }
            }
            return "    "; // Default fallback
        }
        
        /// <summary>
        /// Gets proper indentation for date data by analyzing the date block
        /// </summary>
        private string GetIndentationFromDateBlock(List<string> lines, int currentIndex)
        {
            // Look backwards to find the date block
            for (int i = currentIndex; i >= 0; i--)
            {
                string line = lines[i];
                if (line.Contains("[\"date\"]"))
                {
                    // Count the indentation of the date block
                    int indentCount = 0;
                    foreach (char c in line)
                    {
                        if (c == ' ') indentCount++;
                        else break;
                    }
                    // Date fields should be indented 4 more spaces than the date block
                    return new string(' ', indentCount + 4);
                }
            }
            return "    "; // Default fallback
        }
        
        /// <summary>
        /// Gets proper indentation for weather data by analyzing the parent weather block
        /// </summary>
        private string GetIndentationFromWeatherBlock(List<string> lines, int currentIndex)
        {
            // Look backwards to find the parent weather block (clouds, season, etc.)
            for (int i = currentIndex; i >= 0; i--)
            {
                string line = lines[i];
                if (line.Contains("[\"clouds\"]") || line.Contains("[\"season\"]") || 
                    line.Contains("[\"fog\"]") || line.Contains("[\"visibility\"]"))
                {
                    // Count the indentation of the parent block
                    int indentCount = 0;
                    foreach (char c in line)
                    {
                        if (c == ' ') indentCount++;
                        else break;
                    }
                    // Weather data should be indented 4 more spaces than the parent block
                    return new string(' ', indentCount + 4);
                }
            }
            return "    "; // Default fallback
        }

        private void SaveDictionaryFile()
        {
            string dictionaryFilePath = ZipService.GetDictionaryFilePath(_extractedDirectory);
            if (dictionaryFilePath != null)
            {
                // Write with LF line endings to match original format
                File.WriteAllText(dictionaryFilePath, string.Join("\n", _dictionaryLines));
            }
        }

        private Match FindPatternMatch(List<string> lines, string pattern)
        {
            var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
            var text = string.Join("\n", lines);
            return regex.Match(text);
        }

        private bool ReplacePatternMatch(List<string> lines, string pattern, string replacement)
        {
            var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
            var text = string.Join("\n", lines);
            
            // Check if pattern matches before replacing
            if (!regex.IsMatch(text))
            {
                return false;
            }
            
            var newText = regex.Replace(text, replacement);
            var newLines = newText.Split('\n').ToList();
            
            lines.Clear();
            lines.AddRange(newLines);
            return true;
        }

        private int ExtractNumber(string line)
        {
            var match = Regex.Match(line, @"\d+");
            return match.Success ? int.Parse(match.Value) : 0;
        }

        private string EscapeString(string input)
        {
            return input?.Replace("\"", "\\\"") ?? "";
        }

        private string GetDictionaryValue(string key)
        {
            if (string.IsNullOrEmpty(key) || _dictionaryLines == null || _dictionaryLines.Count == 0)
                return null;

            var pattern = $@"\[\""{key}\""\]\s*=\s*\""([^\""]+)\""";
            var match = FindPatternMatch(_dictionaryLines, pattern);
            if (match?.Groups[1].Value != null)
            {
                // Clean up the text for display in UI - remove backslashes
                return match.Groups[1].Value.Replace("\\", "");
            }
            return null;
        }

        private string GetOriginalDictionaryValue(string key)
        {
            if (string.IsNullOrEmpty(key) || _dictionaryLines == null || _dictionaryLines.Count == 0)
                return null;

            var pattern = $@"\[\""{key}\""\]\s*=\s*\""([^\""]+)\""";
            var match = FindPatternMatch(_dictionaryLines, pattern);
            return match?.Groups[1].Value; // Return original value with backslashes
        }

        private void SetDictionaryValue(string key, string value)
        {
            if (string.IsNullOrEmpty(key) || _dictionaryLines == null || _dictionaryLines.Count == 0)
                return;

            // Find the current clean value first (for comparison)
            string currentCleanValue = GetDictionaryValue(key);
            if (currentCleanValue == value)
                return; // No change needed

            // Find the start and end of this dictionary entry
            int startIndex = -1;
            int endIndex = -1;
            
            for (int i = 0; i < _dictionaryLines.Count; i++)
            {
                if (_dictionaryLines[i].Contains($"[\"{key}\"]"))
                {
                    startIndex = i;
                    // Find the end of this entry (look for the closing quote and comma)
                    for (int j = i; j < _dictionaryLines.Count; j++)
                    {
                        if (_dictionaryLines[j].Contains("\","))
                        {
                            endIndex = j;
                            break;
                        }
                    }
                    break;
                }
            }

            if (startIndex >= 0 && endIndex >= 0)
            {
                // Check if this was originally a single-line entry
                bool isMultiLine = (endIndex > startIndex);
                
                if (isMultiLine || value.Contains("\n"))
                {
                    // Multi-line format
                    string[] lines = value.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                    var newLines = new List<string>();

                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (i == 0)
                        {
                            // First line: key = "value\
                            newLines.Add($"[\"{key}\"] = \"{lines[i]}\\");
                        }
                        else if (i == lines.Length - 1)
                        {
                            // Last line: value",
                            newLines.Add($"{lines[i]}\",");
                        }
                        else
                        {
                            // Middle lines: value\
                            newLines.Add($"{lines[i]}\\");
                        }
                    }

                    // Replace the old lines with new ones
                    _dictionaryLines.RemoveRange(startIndex, endIndex - startIndex + 1);
                    _dictionaryLines.InsertRange(startIndex, newLines);
                }
                else
                {
                    // Single-line format - keep it simple
                    _dictionaryLines[startIndex] = $"[\"{key}\"] = \"{value}\",";
                }
            }
        }
    }
}

