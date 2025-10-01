using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Input;
using System.Windows;
using Microsoft.Win32;
using EditMizApp.Models;
using EditMizApp.Services;

namespace EditMizApp.ViewModels
{
    /// <summary>
    /// Main ViewModel for the application
    /// </summary>
    public class MainViewModel : INotifyPropertyChanged
    {
        private MissionData _missionData;
        private string _currentMissionFilePath;
        private string _extractedDirectory;
        private bool _isMissionLoaded;
        private string _statusMessage;
        private System.Collections.Generic.List<WeatherPreset> _availableWeatherPresets;

        public MissionData MissionData
        {
            get => _missionData ?? (_missionData = new MissionData());
            set
            {
                _missionData = value;
                OnPropertyChanged(nameof(MissionData));
            }
        }

        public string CurrentMissionFilePath
        {
            get => _currentMissionFilePath;
            set
            {
                _currentMissionFilePath = value;
                OnPropertyChanged(nameof(CurrentMissionFilePath));
                OnPropertyChanged(nameof(CurrentMissionFileName));
            }
        }

        public string CurrentMissionFileName => Path.GetFileName(_currentMissionFilePath);

        public bool IsMissionLoaded
        {
            get => _isMissionLoaded;
            set
            {
                _isMissionLoaded = value;
                OnPropertyChanged(nameof(IsMissionLoaded));
                OnPropertyChanged(nameof(IsMissionNotLoaded));
            }
        }

        public bool IsMissionNotLoaded => !_isMissionLoaded;

        public string StatusMessage
        {
            get => _statusMessage ?? "Ready";
            set
            {
                _statusMessage = value;
                OnPropertyChanged(nameof(StatusMessage));
            }
        }

        public System.Collections.Generic.List<WeatherPreset> AvailableWeatherPresets
        {
            get => _availableWeatherPresets ?? (_availableWeatherPresets = WeatherPresetService.GetAllPresets());
            set
            {
                _availableWeatherPresets = value;
                OnPropertyChanged(nameof(AvailableWeatherPresets));
            }
        }

        // Commands
        public ICommand OpenMissionCommand { get; }
        public ICommand SaveMissionCommand { get; }
        public ICommand SaveAsMissionCommand { get; }
        public ICommand NewMissionCommand { get; }
        public ICommand ApplyWeatherPresetCommand { get; }

        public MainViewModel()
        {
            OpenMissionCommand = new RelayCommand(OpenMission);
            SaveMissionCommand = new RelayCommand(SaveMission, () => IsMissionLoaded);
            SaveAsMissionCommand = new RelayCommand(SaveAsMission, () => IsMissionLoaded);
            NewMissionCommand = new RelayCommand(NewMission);
            ApplyWeatherPresetCommand = new RelayCommand<WeatherPreset>(ApplyWeatherPreset);
        }

        private void OpenMission()
        {
            try
            {
                var openFileDialog = new OpenFileDialog
                {
                    Title = "Open DCS Mission File",
                    Filter = "DCS Mission Files (*.miz)|*.miz|All Files (*.*)|*.*",
                    DefaultExt = "miz"
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    LoadMissionFile(openFileDialog.FileName);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error opening mission file: {ex.Message}";
                MessageBox.Show($"Error opening mission file:\n{ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMissionFile(string filePath)
        {
            try
            {
                StatusMessage = "Loading mission file...";

                // Clean up previous extraction if any
                if (!string.IsNullOrEmpty(_extractedDirectory))
                {
                    ZipService.CleanupTempDirectory(_extractedDirectory);
                }

                // Extract the mission file
                _extractedDirectory = ZipService.ExtractMissionFile(filePath);
                CurrentMissionFilePath = filePath;

                // Parse the mission data
                var missionFileService = new MissionFileService(_extractedDirectory);
                MissionData = missionFileService.ParseMissionData();

                IsMissionLoaded = true;
                StatusMessage = $"Mission loaded: {CurrentMissionFileName}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading mission: {ex.Message}";
                MessageBox.Show($"Error loading mission file:\n{ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                IsMissionLoaded = false;
            }
        }

        private void SaveMission()
        {
            if (!IsMissionLoaded || string.IsNullOrEmpty(CurrentMissionFilePath))
                return;

            try
            {
                StatusMessage = "Saving mission file...";
                SaveMissionToFile(CurrentMissionFilePath);
                StatusMessage = $"Mission saved: {CurrentMissionFileName}";
                MessageBox.Show("Mission saved successfully!", "Success", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error saving mission: {ex.Message}";
                MessageBox.Show($"Error saving mission file:\n{ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveAsMission()
        {
            if (!IsMissionLoaded)
                return;

            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Title = "Save DCS Mission File As",
                    Filter = "DCS Mission Files (*.miz)|*.miz|All Files (*.*)|*.*",
                    DefaultExt = "miz",
                    FileName = Path.GetFileNameWithoutExtension(CurrentMissionFilePath) + "_edited"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    StatusMessage = "Saving mission file...";
                    SaveMissionToFile(saveFileDialog.FileName);
                    CurrentMissionFilePath = saveFileDialog.FileName;
                    StatusMessage = $"Mission saved as: {CurrentMissionFileName}";
                    MessageBox.Show("Mission saved successfully!", "Success", 
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error saving mission: {ex.Message}";
                MessageBox.Show($"Error saving mission file:\n{ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveMissionToFile(string filePath)
        {
            if (string.IsNullOrEmpty(_extractedDirectory))
                throw new InvalidOperationException("No mission is currently loaded");

            var missionFileService = new MissionFileService(_extractedDirectory);
            missionFileService.UpdateMissionData(MissionData);
            ZipService.CreateMissionFile(_extractedDirectory, filePath);
        }

        private void NewMission()
        {
            try
            {
                var result = MessageBox.Show(
                    "This will create a new mission with default settings. Continue?", 
                    "New Mission", 
                    MessageBoxButton.YesNo, 
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // Clean up previous extraction if any
                    if (!string.IsNullOrEmpty(_extractedDirectory))
                    {
                        ZipService.CleanupTempDirectory(_extractedDirectory);
                    }

                    MissionData = new MissionData();
                    CurrentMissionFilePath = null;
                    IsMissionLoaded = false;
                    StatusMessage = "New mission created";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error creating new mission: {ex.Message}";
                MessageBox.Show($"Error creating new mission:\n{ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyWeatherPreset(WeatherPreset preset)
        {
            if (preset != null && MissionData?.Weather != null)
            {
                MissionData.Weather.Preset = preset;
                StatusMessage = $"Applied weather preset: {preset.DisplayName}";
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// Cleanup method to be called when the application is closing
        /// </summary>
        public void Cleanup()
        {
            if (!string.IsNullOrEmpty(_extractedDirectory))
            {
                ZipService.CleanupTempDirectory(_extractedDirectory);
            }
        }
    }

    /// <summary>
    /// Simple relay command implementation
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object parameter)
        {
            return _canExecute?.Invoke() ?? true;
        }

        public void Execute(object parameter)
        {
            _execute();
        }
    }

    /// <summary>
    /// Generic relay command implementation
    /// </summary>
    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T> _execute;
        private readonly Func<T, bool> _canExecute;

        public RelayCommand(Action<T> execute, Func<T, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object parameter)
        {
            return _canExecute?.Invoke((T)parameter) ?? true;
        }

        public void Execute(object parameter)
        {
            _execute((T)parameter);
        }
    }
}
