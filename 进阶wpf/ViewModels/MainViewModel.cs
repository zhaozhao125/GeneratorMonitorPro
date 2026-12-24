using GeneratorMonitorPro.Enums;
using GeneratorMonitorPro.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text;

namespace GeneratorMonitorPro.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        public List<DeviceConfig> DeviceConfigs { get; } = new List<DeviceConfig>();
        public ObservableCollection<GeneratorDevice> DeviceList
        {
            get;
        } = new ObservableCollection<GeneratorDevice>();
        private string _message = "系统初始化成功";

        public string Message
        {
            get
            {
                return _message;
            }
            set
            {
                SetProperty(ref _message, value);
            }
        }

        private string _systemStatus = "系统状态：就绪";
        public string SystemStatus
        {
            get
            {
                return _systemStatus;
            }
            set
            {
                SetProperty(ref _systemStatus, value);
            }
        }

        private double _voltage = 0;
        public double Voltage
        {
            get
            {
                return _voltage;
            }
            set
            {
                SetProperty(ref _voltage, value);
            }
        }
        public MainViewModel() {
            InitializeDeviceConfigs();
            InitializeDevices(); // 初始化设备对象
        }
        private void InitializeDeviceConfigs() {
            DeviceConfig device1 = new DeviceConfig()
            {
                Id = 1,
                Name = "1号发电机",
                Ip = "127.0.0.1",
                Port = 1502,
                SlaveId = 1,
                StartAddress = 0,
                RegisterCount = 5,
                IsEnabled = true
            };
            DeviceConfig device2 = new DeviceConfig()
            {
                Id = 2,
                Name = "2号发电机",
                Ip = "127.0.0.1",
                Port = 1502,
                SlaveId = 2,
                StartAddress = 0,
                RegisterCount = 5,
                IsEnabled = true
            };


            // 创建3号发电机配置
            DeviceConfig device3 = new DeviceConfig()
            {
                Id = 3,
                Name = "3号发电机",
                Ip = "127.0.0.1",
                Port = 1502,
                SlaveId = 3,
                StartAddress = 0,
                RegisterCount = 5,
                IsEnabled = true
            };
            DeviceConfigs.Add(device1);
            DeviceConfigs.Add(device2);
            DeviceConfigs.Add(device3);
        }

        private void InitializeDevices() {
            List<DeviceConfig> enabledConfigs =
               DeviceConfigs
                   .Where(config => config.IsEnabled)
                   .ToList();

            // 遍历配置集合
            foreach (DeviceConfig config in enabledConfigs)
            {
                // 根据配置创建完整设备对象
                GeneratorDevice device =
                    new GeneratorDevice(config);

                // 添加到设备集合
                DeviceList.Add(device);
            }
        }
        public async Task TestBindingAsync()
        {


            // 查找1号发电机
            GeneratorDevice? device =
                DeviceList.FirstOrDefault(
                    item => item.Config.Id == 1
                );

            if (device == null)
            {
                Message = "未找到1号发电机";
                return;
            }
            Message = "设备对象初始化完成";

            SystemStatus =
                $"设备总数量：{DeviceList.Count}";

            await Task.Delay(2000);
            // // 第一次：模拟建立连接
            device.ConnectionStatus =
                ConnectionStatus.Connecting;

            Message = "正在连接1号发电机...";
            await Task.Delay(2000);

            // 第二次：模拟采集成功
            GeneratorData data1 = new GeneratorData()
            {
                Voltage = 380.5,
                Current = 125.6,
                //Frequency = 50.0,
                RPM = 1500,
                RunStatus = GeneratorRunStatus.Running
            };
            device.UpdateData(data1);
            Message = "1号发电机采集成功";

            await Task.Delay(3000);
            // 第三次：模拟实时数据变化
            GeneratorData data2 = new GeneratorData()
            {
                Voltage = 395.6,
                Current = 130.8,
                //Frequency = 50.1,
                RPM = 1502,
                RunStatus = GeneratorRunStatus.Running
            };
            device.UpdateData(data2);
            Message = "实时数据更新成功";

            await Task.Delay(3000);
            // 第四次：模拟通信失败
            device.MarkFailure("读取PLC数据超时");

            Message = "1号发电机通信失败";

            await Task.Delay(3000);

            // 第五次：再次通信失败
            device.MarkFailure("TCP连接失败");

            Message = "连续两次通信失败";

            await Task.Delay(3000);
            // 第六次：模拟等待重连
            device.ConnectionStatus =
               ConnectionStatus.Reconnecting;

            device.NextRetryTime =
                DateTime.Now.AddSeconds(3);

            Message = "等待3秒后重新连接";

            await Task.Delay(3000);
            // 第七次：模拟恢复通信
            GeneratorData data3 = new GeneratorData()
            {
                Voltage = 400.8,
                Current = 128.5,
                //Frequency = 50.0,
                RPM = 1500,
                RunStatus = GeneratorRunStatus.Running
            };

            device.UpdateData(data3);

            Message = "通信恢复，设备模型验证成功";

            SystemStatus = "系统状态：验证完成";

        }
    }
    
}
