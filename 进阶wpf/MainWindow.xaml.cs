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
using System.ComponentModel;

namespace GeneratorMonitorPro
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        // 保存正在运行的采集任务
        private Task? _collectionTask;
        // 防止重复执行关闭逻辑
        private bool _isClosing = false;

        // 是否允许窗口真正关闭
        private bool _allowClose = false;
        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            DataContext = _viewModel;
            Loaded += MainWindow_Loaded;
            // 新增：窗口关闭之前
            Closing += MainWindow_Closing;
            Closed += MainWindow_Closed;
        }
        private async void MainWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                // 执行设备通信测试
                //await _viewModel.TestConnectionAsync();
                // 保存采集任务
                _collectionTask = _viewModel.TestConnectionAsync();

                // 等待采集任务结束
                await _collectionTask;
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

        // 窗口关闭前执行
        private async void MainWindow_Closing(
            object? sender,
            CancelEventArgs e)
        {
            // 1. 已完成清理，允许窗口关闭
            if (_allowClose)
            {
                return;
            }

            // 2. 暂时阻止窗口关闭
            e.Cancel = true;

            // 3. 防止用户重复点击关闭按钮
            if (_isClosing)
            {
                return;
            }

            _isClosing = true;

            Debug.WriteLine("[窗口关闭] 开始停止采集");

            try
            {
                // 4. 通知采集任务取消
                _viewModel.CancelCollection();

                // 5. 等待采集任务真正结束
                if (_collectionTask != null)
                {
                    await _collectionTask;
                }

                Debug.WriteLine("[窗口关闭] 采集任务已经结束");
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine("[窗口关闭] 采集任务已取消");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[窗口关闭] 异常：{ex}");
            }
            finally
            {
                // 6. 等当前Closing事件返回后再关闭窗口
                await Task.Yield();

                // 7. 允许真正关闭
                _allowClose = true;

                // 8. 再次触发窗口关闭
                Close();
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