using GeneratorMonitorPro.Communication.Transport;
using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace GeneratorMonitorPro.Communication.Protocol
{
    public sealed class ModbusResponseReader
    {
        // TCP底层通信对象
        private readonly TcpTransport _transport;

        // Length字段之前及其自身共6个字节
        private const int HeaderPrefixLength = 6;
        private const int MinLength = 3;
        // Modbus TCP最大完整报文长度为260字节
        // Length最大值为260 - 6
        private const int MaxLength = 254;
        public ModbusResponseReader(
          TcpTransport transport)
        {
            ArgumentNullException.ThrowIfNull(
                transport
            );

            _transport = transport;
        }

        public async Task<byte[]> ReadResponseAsync(CancellationToken cancellationToken = default)
        {
            // 1. 检查是否已经请求取消
            cancellationToken.ThrowIfCancellationRequested();

            Debug.WriteLine(
                "========== 开始接收Modbus响应 =========="
            );

            // 2. 精确读取前6个字节
            // TransactionId + ProtocolId + Length
            byte[] header =
                await _transport.ReceiveExactlyAsync(
                    HeaderPrefixLength,
                    cancellationToken
                );

            Debug.WriteLine(
                $"[ResponseReader] 前6字节：" +
                $"{BitConverter.ToString(header).Replace("-", " ")}"
            );

            // 3. 读取Length字段
            // 下标4为高字节，下标5为低字节
            ushort length =
                BinaryPrimitives.ReadUInt16BigEndian(
                    header.AsSpan(4, 2)
                );

            Debug.WriteLine(
                $"[ResponseReader] Length：{length}"
            );

            // 4. 检查长度是否合法
            // 防止读取异常长度的数据
            if (length < MinLength ||
                length > MaxLength)
            {
                throw new InvalidDataException(
                    $"Modbus TCP Length字段异常：{length}"
                );
            }

            // 5. 计算完整报文长度
            int totalLength =
                HeaderPrefixLength + length;

            Debug.WriteLine(
                $"[ResponseReader] 完整报文长度：" +
                $"{totalLength}字节"
            );

            // 6. 根据Length动态读取剩余数据
            // 其中包含UnitId和PDU
            byte[] body =
                await _transport.ReceiveExactlyAsync(
                    length,
                    cancellationToken
                );

            Debug.WriteLine(
                $"[ResponseReader] 剩余数据：" +
                $"{BitConverter.ToString(body).Replace("-", " ")}"
            );

            // 7. 创建完整响应报文数组
            byte[] response = new byte[totalLength];

            // 8. 复制前6个字节
            Array.Copy(
                header,
                0,
                response,
                0,
                HeaderPrefixLength
            );

            // 9. 复制剩余数据
            Array.Copy(
                body,
                0,
                response,
                HeaderPrefixLength,
                length
            );

            // 10. 输出完整报文
            Debug.WriteLine(
                $"[ResponseReader] 完整响应：" +
                $"{BitConverter.ToString(response).Replace("-", " ")}"
            );

            Debug.WriteLine(
                $"[ResponseReader] 接收完成，" +
                $"共{response.Length}字节"
            );

            // 11. 返回一条完整响应报文
            return response;
        }
    }
}
