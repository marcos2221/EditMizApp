using System;
using System.ComponentModel;
using EditMizApp.Services;

namespace EditMizApp.Models
{
    /// <summary>
    /// Represents weather data for the mission
    /// </summary>
    public class WeatherData : INotifyPropertyChanged
    {
        private WeatherPreset _preset;
        private int _cloudDensity;
        private double _cloudBaseFeet;
        private double _cloudThicknessFeet;
        private int _precipitation;
        private double _temperature;
        private double _pressure;
        private double _visibility;

        public WeatherPreset Preset
        {
            get => _preset ?? (_preset = WeatherPresetService.GetNothingPreset());
            set
            {
                _preset = value;
                OnPropertyChanged(nameof(Preset));
                OnPropertyChanged(nameof(ShowCustomControls));
                OnPropertyChanged(nameof(CanSelectRain));
                OnPropertyChanged(nameof(CanSelectThunderstorm));
                
                // Auto-adjust cloud base to be within preset constraints
                ValidateAndAdjustCloudBase();
            }
        }

        public int CloudDensity
        {
            get => _cloudDensity;
            set
            {
                _cloudDensity = Math.Max(0, Math.Min(10, value));
                OnPropertyChanged(nameof(CloudDensity));
                OnPropertyChanged(nameof(CanSelectRain));
                OnPropertyChanged(nameof(CanSelectThunderstorm));
                
                // Auto-adjust precipitation based on density constraints
                ValidateAndAdjustPrecipitation();
            }
        }

        /// <summary>
        /// Cloud base in feet (for UI display)
        /// </summary>
        public double CloudBaseFeet
        {
            get => _cloudBaseFeet;
            set
            {
                // Apply constraints based on selected preset
                var preset = Preset;
                if (preset != null)
                {
                    var constrainedValue = Math.Max(preset.MinBaseFeet, Math.Min(preset.MaxBaseFeet, value));
                    _cloudBaseFeet = constrainedValue;
                }
                else
                {
                    _cloudBaseFeet = value;
                }
                OnPropertyChanged(nameof(CloudBaseFeet));
            }
        }

        /// <summary>
        /// Cloud thickness in feet (for UI display)
        /// </summary>
        public double CloudThicknessFeet
        {
            get => _cloudThicknessFeet;
            set
            {
                _cloudThicknessFeet = Math.Max(656, Math.Min(6562, value)); // 656 to 6562 feet
                OnPropertyChanged(nameof(CloudThicknessFeet));
            }
        }

        /// <summary>
        /// Precipitation type: 0 = None, 1 = Rain, 2 = Thunderstorm
        /// </summary>
        public int Precipitation
        {
            get => _precipitation;
            set
            {
                _precipitation = Math.Max(0, Math.Min(2, value));
                OnPropertyChanged(nameof(Precipitation));
            }
        }

        /// <summary>
        /// Whether to show custom controls (only for "Nothing" preset)
        /// </summary>
        public bool ShowCustomControls => Preset?.DisplayName == "Nothing";

        /// <summary>
        /// Whether rain can be selected (density > 4)
        /// </summary>
        public bool CanSelectRain => CloudDensity > 4;

        /// <summary>
        /// Whether thunderstorm can be selected (density > 7)
        /// </summary>
        public bool CanSelectThunderstorm => CloudDensity > 7;

        /// <summary>
        /// Temperature in Celsius
        /// </summary>
        public double Temperature
        {
            get => _temperature;
            set
            {
                _temperature = Math.Max(-50, Math.Min(50, value)); // -50 to 50 Celsius
                OnPropertyChanged(nameof(Temperature));
            }
        }

        /// <summary>
        /// Pressure in mmHg
        /// </summary>
        public double Pressure
        {
            get => _pressure;
            set
            {
                _pressure = Math.Max(720, Math.Min(800, value)); // 720-800 mmHg
                OnPropertyChanged(nameof(Pressure));
            }
        }

        /// <summary>
        /// Visibility in meters
        /// </summary>
        public double Visibility
        {
            get => _visibility;
            set
            {
                _visibility = Math.Max(0, Math.Min(80000, value)); // 0-80km
                OnPropertyChanged(nameof(Visibility));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// Validates and adjusts precipitation based on cloud density constraints
        /// </summary>
        private void ValidateAndAdjustPrecipitation()
        {
            if (_precipitation == 1 && !CanSelectRain) // Rain selected but density <= 4
            {
                _precipitation = 0; // Set to None
                OnPropertyChanged(nameof(Precipitation));
            }
            else if (_precipitation == 2 && !CanSelectThunderstorm) // Thunderstorm selected but density <= 7
            {
                _precipitation = CanSelectRain ? 1 : 0; // Set to Rain if possible, otherwise None
                OnPropertyChanged(nameof(Precipitation));
            }
        }

        /// <summary>
        /// Validates and adjusts cloud base to be within preset constraints
        /// </summary>
        private void ValidateAndAdjustCloudBase()
        {
            if (_preset != null)
            {
                var constrainedValue = Math.Max(_preset.MinBaseFeet, Math.Min(_preset.MaxBaseFeet, _cloudBaseFeet));
                if (Math.Abs(constrainedValue - _cloudBaseFeet) > 0.1) // Only update if significantly different
                {
                    // Update the field directly to avoid recursion
                    _cloudBaseFeet = constrainedValue;
                    OnPropertyChanged(nameof(CloudBaseFeet));
                }
            }
        }

        public WeatherData()
        {
            Preset = WeatherPresetService.GetNothingPreset();
            CloudDensity = 0;
            CloudBaseFeet = 2500; // Default to middle of "Nothing" range
            CloudThicknessFeet = 2000;
            Precipitation = 0;
            Temperature = 15;
            Pressure = 760;
            Visibility = 80000;
        }
    }

    /// <summary>
    /// Represents wind data at a specific altitude
    /// </summary>
    public class WindData : INotifyPropertyChanged
    {
        private double _speed;
        private double _direction;

        public double Speed
        {
            get => _speed;
            set
            {
                _speed = Math.Max(0, Math.Min(100, value)); // 0-100 knots (converted from m/s)
                OnPropertyChanged(nameof(Speed));
            }
        }

        public double Direction
        {
            get => _direction;
            set
            {
                _direction = Math.Max(0, Math.Min(359, value)); // 0-359 degrees
                OnPropertyChanged(nameof(Direction));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public WindData()
        {
            Speed = 0;
            Direction = 0;
        }
    }
}

