using System;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace GeneratorMonitorPro.Communication.Transport
{
    public class TcpTransport : IDisposable
    {
        private TcpClient? _client;
        private bool _disposed;

        public async Task connectAsync(string ip, int port) {
            // 1. 检查当前对象是否已经释放
            ObjectDisposedException.ThrowIf(
                _disposed,
                this
            );
            // 2. 检查IP参数
            ArgumentException.ThrowIfNullOrWhiteSpace(ip);
            // 3. 检查端口范围
            if (port < 1 || port > 65535)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(port),
                    "端口号必须在1到65535之间"
                );
            }
            if (_client != null)
            {
                throw new InvalidOperationException(
                    "当前TCP客户端已经存在"
                );
            }
            TcpClient client = new TcpClient();
            _client = client;
            try
            {
                Debug.WriteLine(
                     $"正在连接设备：{ip}:{port}"
                 );
                await client.ConnectAsync(ip, port);
                // 7. 防止等待期间窗口已经关闭
                ObjectDisposedException.ThrowIf(
                    _disposed,
                    this
                );
                Debug.WriteLine(
                   $"TCP连接成功：{ip}:{port}"
               );
            }
            catch {
                client.Dispose();

                // 清空客户端引用
                _client = null;

                // 10. 将异常继续交给调用方处理
                throw;
            }
        }

        public void Dispose() {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            _client?.Dispose();

            // 清空对象引用
            _client = null;

            Debug.WriteLine("TCP资源已释放");
        }
    }
}
