using System;
using System.ComponentModel;

namespace EditMizApp.Models
{
    /// <summary>
    /// Represents the core mission data that can be edited
    /// </summary>
    public class MissionData : INotifyPropertyChanged
    {
        private string _missionName;
        private DateTime _missionDate;
        private int _missionHour;
        private int _missionMinute;
        private string _situation;
        private string _blueTask;
        private string _redTask;
        private string _neutralTask;
        private WeatherData _weather;
        private MissionOptions _options;

        public string MissionName
        {
            get => _missionName;
            set
            {
                _missionName = value;
                OnPropertyChanged(nameof(MissionName));
            }
        }

        public DateTime MissionDate
        {
            get => _missionDate;
            set
            {
                _missionDate = value;
                OnPropertyChanged(nameof(MissionDate));
            }
        }

        public int MissionHour
        {
            get => _missionHour;
            set
            {
                _missionHour = Math.Max(0, Math.Min(23, value)); // Clamp between 0-23
                OnPropertyChanged(nameof(MissionHour));
            }
        }

        public int MissionMinute
        {
            get => _missionMinute;
            set
            {
                _missionMinute = Math.Max(0, Math.Min(59, value)); // Clamp between 0-59
                OnPropertyChanged(nameof(MissionMinute));
            }
        }

        public string Situation
        {
            get => _situation;
            set
            {
                _situation = value;
                OnPropertyChanged(nameof(Situation));
            }
        }

        public string BlueTask
        {
            get => _blueTask;
            set
            {
                _blueTask = value;
                OnPropertyChanged(nameof(BlueTask));
            }
        }

        public string RedTask
        {
            get => _redTask;
            set
            {
                _redTask = value;
                OnPropertyChanged(nameof(RedTask));
            }
        }

        public string NeutralTask
        {
            get => _neutralTask;
            set
            {
                _neutralTask = value;
                OnPropertyChanged(nameof(NeutralTask));
            }
        }

        public WeatherData Weather
        {
            get => _weather ?? (_weather = new WeatherData());
            set
            {
                _weather = value;
                OnPropertyChanged(nameof(Weather));
            }
        }

        public MissionOptions Options
        {
            get => _options ?? (_options = new MissionOptions());
            set
            {
                _options = value;
                OnPropertyChanged(nameof(Options));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public MissionData()
        {
            MissionDate = DateTime.Now;
            MissionHour = 12;
            MissionMinute = 0;
            Weather = new WeatherData();
            Options = new MissionOptions();
        }
    }

    /// <summary>
    /// Represents mission options like turbulence, wind, etc.
    /// </summary>
    public class MissionOptions : INotifyPropertyChanged
    {
        private double _turbulence;
        
        // Wind at different altitudes
        private WindData _windAt8000;
        private WindData _windAtGround;
        private WindData _windAt2000;

        public double Turbulence
        {
            get => _turbulence;
            set
            {
                _turbulence = Math.Max(0, Math.Min(11.6, value)); // Clamp between 0 and 11.6 knots
                OnPropertyChanged(nameof(Turbulence));
            }
        }

        // Wind properties for different altitudes
        public WindData WindAt8000
        {
            get => _windAt8000 ?? (_windAt8000 = new WindData());
            set
            {
                _windAt8000 = value;
                OnPropertyChanged(nameof(WindAt8000));
            }
        }

        public WindData WindAtGround
        {
            get => _windAtGround ?? (_windAtGround = new WindData());
            set
            {
                _windAtGround = value;
                OnPropertyChanged(nameof(WindAtGround));
            }
        }

        public WindData WindAt2000
        {
            get => _windAt2000 ?? (_windAt2000 = new WindData());
            set
            {
                _windAt2000 = value;
                OnPropertyChanged(nameof(WindAt2000));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public MissionOptions()
        {
            Turbulence = 0.0;
            WindAt8000 = new WindData();
            WindAtGround = new WindData();
            WindAt2000 = new WindData();
        }
    }
}
