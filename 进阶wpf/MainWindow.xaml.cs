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
using System.Diagnostics;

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
            try
            {
                // 执行设备通信测试
                await _viewModel.TestConnectionAsync();
            }
            catch (Exception ex)
            {
                // 打印完整异常信息
                Debug.WriteLine(
                    $"[MainWindow] 未处理异常：{ex}"
                );

                // 窗口关闭后不再弹出提示
                if (!IsLoaded)
                {
                    return;
                }

                // 弹出错误提示
                MessageBox.Show(
                    this,
                    ex.Message,
                    "程序运行异常",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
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