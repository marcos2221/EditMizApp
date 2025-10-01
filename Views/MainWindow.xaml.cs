using System;
using System.Windows;
using EditMizApp.ViewModels;

namespace EditMizApp.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            DataContext = _viewModel;
            
            // Handle window closing to cleanup resources
            Closing += MainWindow_Closing;
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _viewModel?.Cleanup();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "DCS Mission Editor v1.0\n\n" +
                "A tool for editing DCS World mission files (.miz)\n\n" +
                "Features:\n" +
                "• Edit mission name, date, time, and briefing\n" +
                "• Configure weather settings with presets\n" +
                "• Adjust mission options like turbulence and wind\n" +
                "• Visual weather preset selection\n\n" +
                "Created by Tupper for DCS Mission Builders group.\n\n" +
                "Built with WPF and C#",
                "About DCS Mission Editor",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
