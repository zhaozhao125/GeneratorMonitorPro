using System;
using System.Collections.Generic;
using System.Text;

namespace GeneratorMonitorPro.Enums
{
    public  enum ConnectionStatus
    {
        /// <summary>
        /// 尚未连接或已经主动停止通信
        /// </summary>
        Disconnected = 0,

        /// <summary>
        /// 正在建立连接
        /// </summary>
        Connecting = 1,

        /// <summary>
        /// 通信正常
        /// </summary>
        Online = 2,

        /// <summary>
        /// 通信异常、设备离线
        /// </summary>
        Offline = 3,

        /// <summary>
        /// 等待重连或正在重连
        /// </summary>
        Reconnecting = 4,
         // 通信异常，尚未判定离线
        Error = 5
    }
}
