using System;
using System.Collections.Generic;
using System.Text;

namespace GeneratorMonitorPro.Communication.Exceptions
{
    public sealed class ModbusDeviceException : Exception
    {
        // 设备地址
        public byte SlaveId { get; }

        // 原始请求功能码
        public byte FunctionCode { get; }

        // 设备返回的异常代码
        public byte ExceptionCode { get; }

        // 本次通信事务编号
        public ushort TransactionId { get; }

        public ModbusDeviceException(
            ushort transactionId,
            byte slaveId,
            byte functionCode,
            byte exceptionCode)
                : base(
                    $"设备地址：{slaveId}，" +
                    $"事务编号：{transactionId}，" +
                    $"功能码：0x{functionCode:X2}，" +
                    $"异常码：0x{exceptionCode:X2}，" +
                    $"{GetExceptionMessage(exceptionCode)}"
                )
        {
            TransactionId = transactionId;

            SlaveId = slaveId;

            FunctionCode = functionCode;

            ExceptionCode = exceptionCode;
        }

        private static string GetExceptionMessage(
          byte exceptionCode)
        {
            return exceptionCode switch
            {
                0x01 => "非法功能码，设备不支持该功能",

                0x02 => "非法数据地址，寄存器地址不存在或越界",

                0x03 => "非法数据值，请检查请求参数",

                0x04 => "设备内部故障",

                0x05 => "请求已确认，设备正在处理",

                0x06 => "设备忙，请稍后重试",

                0x08 => "存储器奇偶校验错误",

                0x0A => "网关路径不可用",

                0x0B => "网关目标设备未响应",

                _ => "未知Modbus设备异常"
            };
        }

    }
}
