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
        }
    }
}
