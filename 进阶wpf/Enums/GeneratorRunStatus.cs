using System;
using System.Collections.Generic;
using System.Text;

namespace GeneratorMonitorPro.Enums
{
    public enum GeneratorRunStatus
    {
        /// <summary>
        /// 未知状态
        /// 尚未采集数据或无法识别运行状态
        /// </summary>
        Unknown = -1,

        /// <summary>
        /// 已停止
        /// </summary>
        Stopped = 0,

        /// <summary>
        /// 运行中
        /// </summary>
        Running = 1,

        /// <summary>
        /// 发电机故障
        /// </summary>
        Fault = 2
    }
}
