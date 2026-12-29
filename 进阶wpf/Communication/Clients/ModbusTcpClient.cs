using GeneratorMonitorPro.Communication.Protocol;
using GeneratorMonitorPro.Communication.Transport;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace GeneratorMonitorPro.Communication.Clients
{
    public sealed class ModbusTcpClient
    {
        // TCP底层通信对象
        private readonly TcpTransport _transport;
        // 事务编号生成器
        private readonly TransactionIdGenerator
            _transactionIdGenerator;
        // Modbus响应报文读取器
        private readonly ModbusResponseReader _responseReader;

        public ModbusTcpClient(TcpTransport transport, TransactionIdGenerator transactionIdGenerator)
        {
            // 检查TCP通信对象
            ArgumentNullException.ThrowIfNull(
                transport
            );


            // 检查事务编号生成器
            ArgumentNullException.ThrowIfNull(
                transactionIdGenerator
            );

            // 保存外部传入的对象引用
            _transport = transport;
            _responseReader = new ModbusResponseReader(_transport);

            _transactionIdGenerator =
                transactionIdGenerator;
        }
        public async Task<( ushort TransactionId, byte[] Request )> SendReadHoldingRegistersAsync(  
            byte slaveId, 
            ushort startAddress,  
            ushort registerCount,  
            CancellationToken cancellationToken = default  )
        {
            // 1. 检查是否已经请求取消
            cancellationToken.ThrowIfCancellationRequested();
            // 2. 获取新的事务编号
            ushort transactionId =
                _transactionIdGenerator.Next();
            // 3. 动态构建功能码03请求报文
            byte[] request =
                ModbusRequestBuilder
                    .BuildReadHoldingRegisters(
                        transactionId: transactionId,
                        slaveId: slaveId,
                        startAddress: startAddress,
                        registerCount: registerCount
                    );

            // 4. 输出请求参数
            Debug.WriteLine(
                "========== 发送03功能码请求 =========="
            );

            Debug.WriteLine(
                $"事务编号：{transactionId}"
            );

            Debug.WriteLine(
                $"设备地址：{slaveId}"
            );

            Debug.WriteLine(
                $"起始地址：{startAddress}"
            );

            Debug.WriteLine(
                $"寄存器数量：{registerCount}"
            );

            Debug.WriteLine(
                $"请求报文：" +
                $"{BitConverter.ToString(request).Replace("-", " ")}"
            );
            // 5. 调用底层TCP通信对象发送请求
            await _transport.SendAsync(
                request,
                cancellationToken
            );
            // 6. 输出发送完成信息
            Debug.WriteLine(
                $"[ModbusTcpClient] " +
                $"事务编号{transactionId}请求发送完成"
            );

            // 7. 返回事务编号与请求报文
            return (transactionId, request);
        }



        /// <summary>
        /// 接收一条完整的Modbus TCP响应报文
        /// </summary>
        public Task<byte[]> ReceiveResponseAsync(
            CancellationToken cancellationToken = default)
        {
            return _responseReader.ReadResponseAsync(
                cancellationToken
            );
        }
    }
}
