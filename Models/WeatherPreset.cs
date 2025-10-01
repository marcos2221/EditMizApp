using System.ComponentModel;

namespace EditMizApp.Models
{
    /// <summary>
    /// Represents a weather preset with its constraints and properties
    /// </summary>
    public class WeatherPreset : INotifyPropertyChanged
    {
        private string _displayName;
        private string _internalName;
        private double _minBaseFeet;
        private double _maxBaseFeet;

        /// <summary>
        /// Display name shown to user (e.g., "Light Scattered 1")
        /// </summary>
        public string DisplayName
        {
            get => _displayName;
            set
            {
                _displayName = value;
                OnPropertyChanged(nameof(DisplayName));
            }
        }

        /// <summary>
        /// Internal name used in mission file (e.g., "Preset1")
        /// </summary>
        public string InternalName
        {
            get => _internalName;
            set
            {
                _internalName = value;
                OnPropertyChanged(nameof(InternalName));
            }
        }

        /// <summary>
        /// Minimum cloud base in feet
        /// </summary>
        public double MinBaseFeet
        {
            get => _minBaseFeet;
            set
            {
                _minBaseFeet = value;
                OnPropertyChanged(nameof(MinBaseFeet));
            }
        }

        /// <summary>
        /// Maximum cloud base in feet
        /// </summary>
        public double MaxBaseFeet
        {
            get => _maxBaseFeet;
            set
            {
                _maxBaseFeet = value;
                OnPropertyChanged(nameof(MaxBaseFeet));
            }
        }

        /// <summary>
        /// Minimum cloud base in meters (for storage)
        /// </summary>
        public double MinBaseMeters => FeetToMeters(MinBaseFeet);

        /// <summary>
        /// Maximum cloud base in meters (for storage)
        /// </summary>
        public double MaxBaseMeters => FeetToMeters(MaxBaseFeet);

        public WeatherPreset(string displayName, string internalName, double minBaseFeet, double maxBaseFeet)
        {
            DisplayName = displayName;
            InternalName = internalName;
            MinBaseFeet = minBaseFeet;
            MaxBaseFeet = maxBaseFeet;
        }

        /// <summary>
        /// Converts feet to meters
        /// </summary>
        private double FeetToMeters(double feet)
        {
            return feet * 0.3048;
        }

        /// <summary>
        /// Converts meters to feet
        /// </summary>
        public static double MetersToFeet(double meters)
        {
            return meters / 0.3048;
        }

        public override string ToString()
        {
            return DisplayName;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
