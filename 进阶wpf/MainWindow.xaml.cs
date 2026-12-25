using GeneratorMonitorPro.ViewModels;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using GeneratorMonitorPro.ViewModels;

namespace GeneratorMonitorPro
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            DataContext = _viewModel;
            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
        }
        private async void MainWindow_Loaded(
               object sender,
               RoutedEventArgs e)
        { 
           //await _viewModel.TestBindingAsync();
            await _viewModel.TestConnectionAsync();
        }

        private void MainWindow_Closed(
           object? sender,
           EventArgs e)
        {
            // 释放通信资源
            _viewModel.Dispose();
        }
    }
}