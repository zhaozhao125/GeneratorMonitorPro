using GeneratorMonitorPro.Enums;
using GeneratorMonitorPro.ViewModels;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeneratorMonitorPro.Models
{
    public class GeneratorDevice: ViewModelBase
    {
        public DeviceConfig Config { get; }
        private GeneratorData _data = new GeneratorData();
        public GeneratorData Data
        {
            get
            {
                return _data;
            }

            private set
            {
                SetProperty(ref _data, value);
            }
        }
        private ConnectionStatus _connectionStatus
            = ConnectionStatus.Disconnected;
        public ConnectionStatus ConnectionStatus
        {
            get
            {
                return _connectionStatus;
            }

            set
            {
                SetProperty(ref _connectionStatus, value);
            }
        }
        private bool _isDataValid = false;
        public bool IsDataValid
        {
            get
            {
                return _isDataValid;
            }

            private set
            {
                SetProperty(ref _isDataValid, value);
            }
        }
        private int _failureCount = 0;
        public int FailureCount
        {
            get
            {
                return _failureCount;
            }

            private set
            {
                SetProperty(ref _failureCount, value);
            }
        }

        private DateTime? _lastSuccessTime;
        public DateTime? LastSuccessTime
        {
            get
            {
                return _lastSuccessTime;
            }

            private set
            {
                SetProperty(ref _lastSuccessTime, value);
            }
        }
        private DateTime? _nextRetryTime;
        public DateTime? NextRetryTime
        {
            get
            {
                return _nextRetryTime;
            }

            set
            {
                SetProperty(ref _nextRetryTime, value);
            }
        }
        private string _lastError = string.Empty;
        public string LastError
        {
            get
            {
                return _lastError;
            }

            private set
            {
                SetProperty(ref _lastError, value);
            }
        }
        // 构造函数
        public GeneratorDevice(DeviceConfig config)
        {
            // 防止传入null配置
            ArgumentNullException.ThrowIfNull(config);

            Config = config;
        }
        // 更新采集数据
        public void UpdateData(GeneratorData data) {
            // 检查传入的数据对象
            ArgumentNullException.ThrowIfNull(data);
            Data = data;
            // 更新通信状态
            ConnectionStatus = ConnectionStatus.Online;

            // 数据恢复有效
            IsDataValid = true;

            // 重置失败次数
            FailureCount = 0;

            // 更新最后成功时间
            LastSuccessTime = data.CollectTime;

            // 清除重连时间
            NextRetryTime = null;

            // 清除异常信息
            LastError = string.Empty;
        }
        // 标记设备通信失败
        // 标记通信失败
        public void MarkFailure(string errorMessage)
        {
            // 连续失败次数加1
            FailureCount++;

            // 标记数据无效
            IsDataValid = false;

            // 保存错误信息
            LastError = errorMessage;

            // 标记通信异常
            ConnectionStatus = ConnectionStatus.Error;
        }
        // 标记设备正在连接
        public void MarkConnecting()
        {
            // 更新连接状态
            ConnectionStatus = ConnectionStatus.Connecting;

            // 当前数据暂时无效
            IsDataValid = false;
        }

        // 标记设备主动断开
        public void MarkDisconnected()
        {
            // 更新连接状态
            ConnectionStatus = ConnectionStatus.Disconnected;

            // 数据失效
            IsDataValid = false;

            // 清除下次重连时间
            NextRetryTime = null;
        }
    }
}
