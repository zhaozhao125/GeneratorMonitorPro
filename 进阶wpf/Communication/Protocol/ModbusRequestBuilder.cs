using System;
using System.Collections.Generic;
using System.Text;
using System.Buffers.Binary;

namespace GeneratorMonitorPro.Communication.Protocol
{
    public  static  class ModbusRequestBuilder
    {
        // Modbus TCP 协议标识
        private const ushort ProtocolId = 0;
        // 功能码03：读取保持寄存器
        private const byte ReadHoldingRegistersCode = 0x03;
        // 功能码03请求的完整报文长度
        private const int RequestLength = 12;
        // Length字段的值
        private const ushort MbapLengthValue = 6;
        // 功能码03一次最多读取125个寄存器
        private const ushort MaxRegisterCount = 125;
        // 构建读取保持寄存器的Modbus TCP请求报文
        public static byte[] BuildReadHoldingRegisters(
            ushort transactionId,
            byte slaveId,
            ushort startAddress,
            ushort registerCount)
        {
            // 1. 检查寄存器数量
            if (registerCount == 0 ||
                registerCount > MaxRegisterCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(registerCount),
                    registerCount,
                    "读取寄存器数量必须在1~125之间"
                );
            }

            // 2. 检查最后一个寄存器地址是否越界
            int endAddress =
                startAddress + registerCount - 1;
            if (endAddress > ushort.MaxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(startAddress),
                    startAddress,
                    "读取范围超出寄存器地址上限65535"
                );
            }
            // 3. 创建完整请求报文数组
            byte[] request = new byte[RequestLength];
            // 4. 构建MBAP Header
            // 下标0~1：事务标识
            BinaryPrimitives.WriteUInt16BigEndian(
                request.AsSpan(0, 2),
                transactionId
            );
            // 下标2~3：协议标识
            BinaryPrimitives.WriteUInt16BigEndian(
                request.AsSpan(2, 2),
                ProtocolId
            );
            // 下标4~5：后续数据长度
            BinaryPrimitives.WriteUInt16BigEndian(
                request.AsSpan(4, 2),
                MbapLengthValue
            );
            // 下标6：设备地址
            request[6] = slaveId;
            // 5. 构建PDU
            // 下标7：功能码03
            request[7] = ReadHoldingRegistersCode;
            // 下标8~9：寄存器起始地址
            BinaryPrimitives.WriteUInt16BigEndian(
                request.AsSpan(8, 2),
                startAddress
            );
            // 下标10~11：寄存器数量
            BinaryPrimitives.WriteUInt16BigEndian(
                request.AsSpan(10, 2),
                registerCount
            );
            // 6. 返回完整请求报文
            return request;
        }
    }
}
