using System;
using System.Buffers.Binary;
using System.IO;

namespace GeneratorMonitorPro.Communication.Protocol
{
    public static class ModbusResponseParser
    {
        // 功能码03：读取保持寄存器
        private const byte ReadHoldingRegistersCode = 0x03;
        // 寄存器数据在完整响应报文中的起始下标
        private const int DataStartIndex = 9;
        // 每个保持寄存器占用2个字节
        private const int BytesPerRegister = 2;
        public static ushort[] ParseHoldingRegisters(byte[] response) { 
              // 1. 检查参数是否为null
            ArgumentNullException.ThrowIfNull(response);
            if (response.Length <
               DataStartIndex + BytesPerRegister)
            {
                throw new InvalidDataException(
                    "Modbus正常响应报文长度不足"
                );
            }

            // 3. 确保当前是03功能码正常响应
            if (response[7] != ReadHoldingRegistersCode)
            {
                throw new InvalidDataException(
                    $"无法解析功能码：0x{response[7]:X2}"
                );
            }
            // 4. 获取寄存器数据所占字节数量
            byte byteCount = response[8];

            // 5. 检查寄存器数据长度
            if (byteCount == 0 ||
                byteCount > 250 ||
                byteCount % BytesPerRegister != 0)
            {
                throw new InvalidDataException(
                    $"寄存器数据字节数量异常：{byteCount}"
                );
            }

            // 6. 防止读取范围超出数组
            if (response.Length != DataStartIndex + byteCount)
            {
                throw new InvalidDataException(
                    "寄存器数据长度与报文实际长度不一致"
                );
            }

            // 7. 计算实际寄存器数量
            int registerCount =
                byteCount / BytesPerRegister;


            // 8. 创建寄存器数组
            ushort[] registers =
                new ushort[registerCount];

            for (int i = 0; i < registerCount; i++)
            {
                // 计算当前寄存器的字节偏移量
                int offset =
                    DataStartIndex + i * BytesPerRegister;

                // 按照大端字节序读取两个字节
                ushort value =
                    BinaryPrimitives.ReadUInt16BigEndian(
                        response.AsSpan(
                            offset,
                            BytesPerRegister
                        )
                    );

                // 将解析结果保存到寄存器数组
                registers[i] = value;
            }
            // 10. 返回所有寄存器原始数值
            return registers;
        }
    }
}
