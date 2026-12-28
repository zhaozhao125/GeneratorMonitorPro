using System;
using System.Collections.Generic;
using System.Text;

namespace GeneratorMonitorPro.Models
{
    public class DeviceConfig
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Ip { get; init; } = "127.0.0.1";
        public int Port { get; init; } = 1502;
        public byte SlaveId { get; init; } = 1; //设备编号
        public ushort StartAddress { get; init; } = 0; // 起始地址
        public ushort RegisterCount { get; init; } = 5; // 读取寄存器的数量
        public bool IsEnabled { get; init; } = true;  // 设备是否启用
        /// <summary>
        /// TCP连接超时时间，单位为毫秒。
        /// 默认3000毫秒，即3秒。
        /// </summary>
        public int ConnectTimeoutMs { get; set; } = 3000;
        public string ConnectionKey
        {
            get
            {
                return $"{Ip}:{Port}:{SlaveId}";
            }
        }

    }
}
