using GeneratorMonitorPro.Communication.Exceptions;
using System;
using System.Buffers.Binary;
using System.IO;

namespace GeneratorMonitorPro.Communication.Protocol
{
    public static class ModbusResponseValidator
    {
        // 标准Modbus TCP协议标识
        private const ushort ProtocolId = 0;
        // 功能码03：读取保持寄存器
        private const byte ReadHoldingRegistersCode = 0x03;
        // 异常功能码掩码
        private const byte ExceptionMask = 0x80;
        // 功能码03请求报文固定长度
        private const int RequestLength = 12;
        // Modbus TCP异常响应固定长度
        private const int ExceptionResponseLength = 9;
        /// 校验功能码03的Modbus TCP响应报文
        public static void ValidateReadHoldingRegisters(byte[] request,  byte[] response) {
            // 1. 检查参数是否为null
            ArgumentNullException.ThrowIfNull(request);

            ArgumentNullException.ThrowIfNull(response);
            // 2. 检查原始请求报文
            if (request.Length != RequestLength ||
                request[7] != ReadHoldingRegistersCode)
            {
                throw new ArgumentException(
                    "原始请求不是有效的03功能码请求",
                    nameof(request)
                );
            }
            // 3. 检查响应最小长度
            // 防止后续访问数组时越界
            if (response.Length < ExceptionResponseLength)
            {
                throw new InvalidDataException(
                    $"Modbus响应长度不足，" +
                    $"实际长度：{response.Length}字节"
                );
            }
            // 4. 校验TransactionId
            ushort requestTransactionId =
               BinaryPrimitives.ReadUInt16BigEndian(
                   request.AsSpan(0, 2)
               );
            ushort responseTransactionId =
               BinaryPrimitives.ReadUInt16BigEndian(
                   response.AsSpan(0, 2)
               );

            if (requestTransactionId != responseTransactionId)
            {
                throw new InvalidDataException(
                    $"事务编号不匹配，" +
                    $"请求：{requestTransactionId}，" +
                    $"响应：{responseTransactionId}"
                );
            }
            ushort protocolId =
              BinaryPrimitives.ReadUInt16BigEndian(
                  response.AsSpan(2, 2)
              );
            if (protocolId != ProtocolId)
            {
                throw new InvalidDataException(
                    $"协议标识错误，" +
                    $"预期：0，实际：{protocolId}"
                );
            }
            // 6. 校验Length
            ushort length =
             BinaryPrimitives.ReadUInt16BigEndian(
                 response.AsSpan(4, 2)
             );
            int expectedLength = 6 + length;
            if (length < 3 ||
                length > 254 ||
                response.Length != expectedLength) {
                throw new InvalidDataException(
                      $"Length字段错误，" +
                      $"声明长度：{length}，" +
                      $"报文实际总长度：{response.Length}"
                  );
            }

            byte requestUnitId = request[6];

            byte responseUnitId = response[6];
            if (requestUnitId != responseUnitId)
            {
                throw new InvalidDataException(
                    $"设备地址不匹配，" +
                    $"请求设备：{requestUnitId}，" +
                    $"响应设备：{responseUnitId}"
                );
            }
            // 8. 识别Modbus异常响应
            byte requestFunctionCode = request[7];

            byte responseFunctionCode = response[7];
            // 03 | 80 = 83
            byte exceptionFunctionCode =
                (byte)(requestFunctionCode | ExceptionMask);

            if (responseFunctionCode == exceptionFunctionCode) {
                // 异常响应必须是9个字节
                if (response.Length != ExceptionResponseLength)
                {
                    throw new InvalidDataException(
                        $"Modbus异常响应长度错误，" +
                        $"预期9字节，实际{response.Length}字节"
                    );
                }
                // 提取设备返回的异常原因
                byte exceptionCode = response[8];
                // 抛出自定义Modbus设备异常
                throw new ModbusDeviceException(
                    responseTransactionId,
                    responseUnitId,
                    requestFunctionCode,
                    exceptionCode
                );
            }
            // 9. 校验正常响应功能码
            if (responseFunctionCode != requestFunctionCode)
            {
                throw new InvalidDataException(
                    $"功能码不匹配，" +
                    $"请求：0x{requestFunctionCode:X2}，" +
                    $"响应：0x{responseFunctionCode:X2}"
                );
            }
            // 10. 获取请求的寄存器数量
            ushort registerCount =
               BinaryPrimitives.ReadUInt16BigEndian(
                   request.AsSpan(10, 2)
               );
            // 防止传入不合法的原始请求
            if (registerCount == 0 ||
                registerCount > 125)
            {
                throw new ArgumentException(
                    $"请求寄存器数量错误：{registerCount}",
                    nameof(request)
                );
            }
            // 11. 校验ByteCount
            int expectedByteCount =
              registerCount * 2;

            byte actualByteCount = response[8];
            if (actualByteCount != expectedByteCount)
            {
                throw new InvalidDataException(
                    $"寄存器数据字节数量错误，" +
                    $"预期：{expectedByteCount}，" +
                    $"实际：{actualByteCount}"
                );
            }
            // 12. 校验正常响应完整长度
            int expectedResponseLength =
                9 + expectedByteCount;
            if (response.Length != expectedResponseLength)
            {
                throw new InvalidDataException(
                    $"响应报文总长度错误，" +
                    $"预期：{expectedResponseLength}，" +
                    $"实际：{response.Length}"
                );
            }

        }
    }
}
