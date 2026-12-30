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


        // 连续无响应次数
        private int _noResponseCount = 0;
        public int NoResponseCount
        {
            get
            {
                return _noResponseCount;
            }

            private set
            {
                SetProperty(ref _noResponseCount, value);
            }
        }
        // 连续无响应次数上限
        private const int MaxNoResponseCount = 3;
        // 设备无响应时间上限
        private static readonly TimeSpan OfflineTimeout =
            TimeSpan.FromSeconds(5);

        // 本次监控开始时间
        private DateTime? _monitorStartTime;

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
        // 最后一次收到有效设备响应的时间
        private DateTime? _lastResponseTime;

        public DateTime? LastResponseTime
        {
            get
            {
                return _lastResponseTime;
            }

            private set
            {
                SetProperty(ref _lastResponseTime, value);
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
        // 更新采集数据
        public void UpdateData(GeneratorData data)
        {
            // 检查传入的数据对象
            ArgumentNullException.ThrowIfNull(data);

            // 更新设备数据
            Data = data;

            // 更新通信状态
            ConnectionStatus = ConnectionStatus.Online;

            // 数据恢复有效
            IsDataValid = true;

            // 重置失败次数
            FailureCount = 0;

            // 更新最后成功采集时间
            LastSuccessTime = data.CollectTime;

            // 【第25步新增】记录设备响应时间
            MarkResponse();

            // 清除重连时间
            NextRetryTime = null;

            // 清除异常信息
            LastError = string.Empty;
        }
        // 记录设备最后一次有效响应时间
        public void MarkResponse()
        {
            LastResponseTime = DateTime.Now;
            // 收到有效响应，清零连续无响应次数
            NoResponseCount = 0;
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

            LastResponseTime = DateTime.Now;
        }
        // 标记设备正在连接
        public void MarkConnecting()
        {
            // 记录本次监控开始时间
            _monitorStartTime = DateTime.Now;
            // 清零本次监控的连续无响应次数
            NoResponseCount = 0;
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
        // 记录设备没有有效响应
        public void MarkNoResponse()
        {
            // 1. 连续无响应次数加1
            NoResponseCount++;

            // 2. 标记数据失效
            IsDataValid = false;

            CheckOffline();
        }

        // 检查设备是否离线
        public void CheckOffline()
        {
            // 1. 尚未连接是不需要监控
            if (_monitorStartTime == null)
            {
                return;
            }

            // 2. 主动停止或者已经离线，不重复判断
            if (ConnectionStatus == ConnectionStatus.Disconnected ||
                ConnectionStatus == ConnectionStatus.Offline)
            {
                return;
            }

            // 3. 默认从本次监控开始时间计算
            DateTime referenceTime = _monitorStartTime.Value;

            // 4. 如果本次监控期间收到过有效响应
            // 则从最后响应时间开始计算
            if (LastResponseTime.HasValue &&
                LastResponseTime.Value > referenceTime)
            {
                referenceTime = LastResponseTime.Value;
            }

            // 5. 计算持续无响应的时间
            TimeSpan elapsed = DateTime.Now - referenceTime;

            // 6. 满足任意一个条件，判定设备离线
            if (NoResponseCount >= MaxNoResponseCount ||
                elapsed >= OfflineTimeout)
            {
                ConnectionStatus = ConnectionStatus.Offline;

                IsDataValid = false;
            }
        }
    }
}
