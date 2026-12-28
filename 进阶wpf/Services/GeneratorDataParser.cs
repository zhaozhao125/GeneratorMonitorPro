using GeneratorMonitorPro.Enums;
using GeneratorMonitorPro.Models;
using System;
using System.IO;

namespace GeneratorMonitorPro.Services
{
    public static  class GeneratorDataParser
    {
        // 当前发电机数据映射需要5个寄存器
        private const int RequiredRegisterCount = 5;

        // 电压所在寄存器下标
        private const int VoltageIndex = 0;

        // 电流所在寄存器下标
        private const int CurrentIndex = 1;

        // 频率所在寄存器下标
        private const int FrequencyIndex = 2;

        // 转速所在寄存器下标
        private const int RpmIndex = 3;

        // 运行状态所在寄存器下标
        private const int RunStatusIndex = 4;

        // 电压倍率
        private const double VoltageDivisor = 10.0;

        // 电流倍率
        private const double CurrentDivisor = 10.0;

        // 频率倍率
        private const double FrequencyDivisor = 10.0;
        public static GeneratorData Parse(ushort[] registers) {
            // 1. 检查数组是否为null
            ArgumentNullException.ThrowIfNull(registers);
            // 2. 检查寄存器数量
            if (registers.Length < RequiredRegisterCount)
            {
                throw new InvalidDataException(
                    $"发电机寄存器数据不足，" +
                    $"至少需要{RequiredRegisterCount}个，" +
                    $"实际收到{registers.Length}个"
                );
            }
            // 3. 解析电压
            double voltage =
                registers[VoltageIndex] / VoltageDivisor;

            // 4. 解析电流
            double current =
                registers[CurrentIndex] / CurrentDivisor;

            // 5. 解析频率
            double frequency =
                registers[FrequencyIndex] / FrequencyDivisor;

            // 6. 解析转速
            int rpm = registers[RpmIndex];
            // 7. 解析运行状态
            GeneratorRunStatus runStatus =
                ParseRunStatus(
                    registers[RunStatusIndex]
                );
            // 8. 创建发电机数据对象
            GeneratorData data = new GeneratorData()
            {
                Voltage = voltage,

                Current = current,

                Frequency = frequency,

                RPM = rpm,

                RunStatus = runStatus,

                CollectTime = DateTime.Now
            };

            // 9. 返回解析完成的数据
            return data;
        }
        private static GeneratorRunStatus ParseRunStatus(ushort value) {
            return value switch
            {
                0 => GeneratorRunStatus.Stopped,

                1 => GeneratorRunStatus.Running,

                2 => GeneratorRunStatus.Fault,

                _ => GeneratorRunStatus.Unknown
            };

        }
    }
}
