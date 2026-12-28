using System;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;


namespace GeneratorMonitorPro.Communication.Transport
{
    public class TcpTransport : IDisposable
    {
        private TcpClient? _client;
        private bool _disposed;
        private NetworkStream? _stream;

        public async Task connectAsync(string ip, int port, int timeoutMs = 3000) {
            // 1. 检查当前对象是否已经释放
            ObjectDisposedException.ThrowIf(
                _disposed,
                this
            );
            // 2. 检查IP参数
            ArgumentException.ThrowIfNullOrWhiteSpace(ip);
            Disconnect();
        
            TcpClient client = new TcpClient();
            _client = client;
            // 6. 创建连接超时取消令牌源
            using CancellationTokenSource timeoutCts =
              new CancellationTokenSource(
                  TimeSpan.FromMilliseconds(timeoutMs)
              );

            try
            {
                Debug.WriteLine(
                     $"正在连接设备：{ip}:{port}"
                 );
                await client.ConnectAsync(ip, port, timeoutCts.Token);


                // 7. 防止等待期间窗口已经关闭
                ObjectDisposedException.ThrowIf(
                    _disposed,
                    this
                );

                // 7. 检查此次连接是否已经被断开或替换
                if (!ReferenceEquals(_client, client))
                {
                    throw new InvalidOperationException(
                        "当前TCP连接已经失效"
                    );
                }


                // 获取当前tcp连接的数据流
                _stream = client.GetStream();
                Debug.WriteLine("网络流获取成功");
                // 打印网络流相关信息；
                PrintStreamInfo();
            }
            catch (OperationCanceledException ex)
                 when (timeoutCts.IsCancellationRequested)
                        {
                            Debug.WriteLine(
                                $"TCP连接超时：{ip}:{port}，" +
                                $"超时时间：{timeoutMs}ms"
                            );

                            // 判断当前连接是否仍然属于本次连接
                            if (ReferenceEquals(_client, client))
                            {
                                Disconnect();
                            }
                            else
                            {
                                client.Dispose();
                            }

                            // 将取消异常转换为连接超时异常
                            throw new TimeoutException(
                                $"TCP连接超时：{ip}:{port}，" +
                                $"超时时间：{timeoutMs}ms",
                                ex
                            );
                        }
            catch {
                // 9. 当前连接失败时清理对应资源
                if (ReferenceEquals(_client, client))
                {
                    Disconnect();
                }
                else
                {
                    client.Dispose();
                }

                // 10. 将原始异常继续传递给上层
                throw;
            }
        }

        private NetworkStream GetRequiredStream() {
            // 检查当前通信对象是否已经释放
            ObjectDisposedException.ThrowIf(
                _disposed,
                this
            );
            if (_stream == null)
            {
                throw new InvalidOperationException(
                    "网络流尚未初始化，请先建立TCP连接"
                );
            }
            return _stream;
        }

        private void PrintStreamInfo() {
            // 获取已经初始化的网络流
            NetworkStream stream = GetRequiredStream();
            Debug.WriteLine(
               "---------- 网络流信息 ----------"
           );

            Debug.WriteLine(
                $"是否支持读取：{stream.CanRead}"
            );

            Debug.WriteLine(
                $"是否支持写入：{stream.CanWrite}"
            );

            Debug.WriteLine(
                $"是否支持定位：{stream.CanSeek}"
            );

            Debug.WriteLine(
                $"是否有可读数据：{stream.DataAvailable}"
            );

            Debug.WriteLine(
                $"是否支持超时属性：{stream.CanTimeout}"
            );

            Debug.WriteLine(
                $"同步读取超时：{stream.ReadTimeout}"
            );

            Debug.WriteLine(
                $"同步写入超时：{stream.WriteTimeout}"
            );

            Debug.WriteLine(
                "================================"
            );
        }

        public void Dispose() {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            // 3. 断开连接，释放网络资源
            Disconnect();

            Debug.WriteLine("TCP资源已释放");
        }

        // 发送数据
        public async Task SendAsync(  byte[] data, CancellationToken cancellationToken = default, int timeoutMs = 3000)
        {
            // 1. 检查当前通信对象是否已经释放
            ObjectDisposedException.ThrowIf(
                _disposed,
                this
            );
            // 2. 检查发送数据是否为 null
            ArgumentNullException.ThrowIfNull(data);
            // 3. 检查发送数据是否为空数组
            if (data.Length == 0)
            {
                throw new ArgumentException(
                    "发送数据不能为空",
                    nameof(data)
                );
            }
            // 4. 检查发送超时时间是否合法
            if (timeoutMs <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(timeoutMs),
                    "发送超时时间必须大于0"
                );
            }
            // 5. 获取已经建立连接的网络流
            NetworkStream stream = GetRequiredStream();
  
            // 5. 检查是否已经请求取消
            cancellationToken.ThrowIfCancellationRequested();

            // 创建发送超时取消令牌源
            using CancellationTokenSource timeoutCts =
                new CancellationTokenSource(
                    TimeSpan.FromMilliseconds(timeoutMs)
                );
            // 外部取消或者内部超时，都会触发取消
            using CancellationTokenSource linkedCts =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    timeoutCts.Token
                );
            try
            {
                Debug.WriteLine(
                    $"[TcpTransport] 准备发送数据，" +
                    $"数据长度：{data.Length}字节，" +
                    $"发送超时：{timeoutMs}ms"
                );

                // 【第18步修改】
                // 9. 使用联合取消令牌发送数据
                await stream.WriteAsync(
                    data.AsMemory(),
                    linkedCts.Token
                );

                Debug.WriteLine(
                    $"[TcpTransport] 数据发送成功，" +
                    $"共{data.Length}字节"
                );
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // 10. 外部主动取消
                Debug.WriteLine(
                    "[TcpTransport] 用户主动取消发送"
                );

                // 发送过程中取消，避免继续使用可能存在残缺报文的连接
                if (ReferenceEquals(_stream, stream))
                {
                    Disconnect();
                }

                // 保留原始取消异常
                throw;
            }
            catch (OperationCanceledException ex)
                when (timeoutCts.IsCancellationRequested)
            {
                // 11. 发送超时
                Debug.WriteLine(
                    $"[TcpTransport] TCP发送超时，" +
                    $"超时时间：{timeoutMs}ms"
                );

                // 清理当前发生超时的连接
                if (ReferenceEquals(_stream, stream))
                {
                    Disconnect();
                }

                // 转换为发送超时异常
                throw new TimeoutException(
                    $"TCP发送超时，超时时间：{timeoutMs}ms",
                    ex
                );
            }
            catch
            {
                // 12. 其他发送异常
                if (ReferenceEquals(_stream, stream))
                {
                    Disconnect();
                }

                // 保留原始异常
                throw;
            }
            //// 6. 异步发送全部请求数据
            //await stream.WriteAsync(
            //    data.AsMemory(),
            //    cancellationToken
            //);
        }

        // 接收数据
        public async Task<byte[]> ReceiveExactlyAsync( int length, CancellationToken cancellationToken = default )
        {
            // 1. 检查当前对象是否已经释放
            ObjectDisposedException.ThrowIf(
                _disposed,
                this
            );

            // 2. 检查接收长度是否合法
            if (length <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(length),
                    "接收长度必须大于0"
                );
            }

            // 3. 获取当前网络流
            NetworkStream stream = _stream
                ?? throw new InvalidOperationException(
                    "TCP尚未连接，无法接收数据"
                );

            // 4. 检查是否已经请求取消
            cancellationToken.ThrowIfCancellationRequested();
            // 5. 创建指定长度的接收缓冲区
            byte[] buffer = new byte[length];

            // 6. 异步读取指定数量的字节
            // 数据不足时，会继续异步等待
            await stream.ReadExactlyAsync(
                buffer.AsMemory(),
                cancellationToken
            );
            return buffer;
        }

        //断开连接
        public void Disconnect() 
        {
            // 1. 保存当前网络流和TCP客户端引用
            NetworkStream? stream = _stream;
            TcpClient? client = _client;

            // 2. 清空当前对象中的连接引用
            _stream = null;
            _client = null;
            // 3. 如果当前没有连接资源，直接返回
            if (stream == null && client == null)
            {
                return;
            }
            try
            {
                // 4. 释放网络流
                stream?.Dispose();
                Debug.WriteLine(
                    "[TcpTransport] NetworkStream已释放"
                );
            }
            finally {
                // 5. 即使网络流释放发生异常，
                // 也要尝试释放TCP客户端
                client?.Dispose();
                Debug.WriteLine( "[TcpTransport] TcpClient已释放");
            }
            Debug.WriteLine(   "[TcpTransport] TCP连接已断开" );
        }
       
    }
}
