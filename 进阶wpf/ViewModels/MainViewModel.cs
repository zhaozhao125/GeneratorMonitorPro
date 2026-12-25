using GeneratorMonitorPro.Communication.Transport;
using GeneratorMonitorPro.Enums;
using GeneratorMonitorPro.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Buffers.Binary;
using GeneratorMonitorPro.Communication.Protocol;

namespace GeneratorMonitorPro.ViewModels
{
    public class MainViewModel : ViewModelBase, IDisposable
    {
        public List<DeviceConfig> DeviceConfigs { get; } = new List<DeviceConfig>();
        public ObservableCollection<GeneratorDevice> DeviceList
        {
            get;
        } = new ObservableCollection<GeneratorDevice>();

        private readonly TcpTransport _tcpTransport = new TcpTransport();

        private bool _disposed = false;
        private string _message = "系统初始化成功";

        public string Message
        {
            get
            {
                return _message;
            }
            set
            {
                SetProperty(ref _message, value);
            }
        }

        private string _systemStatus = "系统状态：就绪";
        public string SystemStatus
        {
            get
            {
                return _systemStatus;
            }
            set
            {
                SetProperty(ref _systemStatus, value);
            }
        }

        private double _voltage = 0;
        public double Voltage
        {
            get
            {
                return _voltage;
            }
            set
            {
                SetProperty(ref _voltage, value);
            }
        }
        public MainViewModel() {
            InitializeDeviceConfigs();
            InitializeDevices(); // 初始化设备对象
        }
        private void InitializeDeviceConfigs() {
            DeviceConfig device1 = new DeviceConfig()
            {
                Id = 1,
                Name = "1号发电机",
                Ip = "127.0.0.1",
                Port = 1502,
                SlaveId = 1,
                StartAddress = 0,
                RegisterCount = 5,
                IsEnabled = true
            };
            DeviceConfig device2 = new DeviceConfig()
            {
                Id = 2,
                Name = "2号发电机",
                Ip = "127.0.0.1",
                Port = 1502,
                SlaveId = 2,
                StartAddress = 0,
                RegisterCount = 5,
                IsEnabled = true
            };


            // 创建3号发电机配置
            DeviceConfig device3 = new DeviceConfig()
            {
                Id = 3,
                Name = "3号发电机",
                Ip = "127.0.0.1",
                Port = 1502,
                SlaveId = 3,
                StartAddress = 0,
                RegisterCount = 5,
                IsEnabled = true
            };
            DeviceConfigs.Add(device1);
            DeviceConfigs.Add(device2);
            DeviceConfigs.Add(device3);
        }

        private void InitializeDevices() {
            List<DeviceConfig> enabledConfigs =
               DeviceConfigs
                   .Where(config => config.IsEnabled)
                   .ToList();

            // 遍历配置集合
            foreach (DeviceConfig config in enabledConfigs)
            {
                // 根据配置创建完整设备对象
                GeneratorDevice device =
                    new GeneratorDevice(config);

                // 添加到设备集合
                DeviceList.Add(device);
            }
        }
        public async Task TestBindingAsync()
        {


            // 查找1号发电机
            GeneratorDevice? device =
                DeviceList.FirstOrDefault(
                    item => item.Config.Id == 1
                );

            if (device == null)
            {
                Message = "未找到1号发电机";
                return;
            }
            Message = "设备对象初始化完成";

            SystemStatus =
                $"设备总数量：{DeviceList.Count}";

            await Task.Delay(2000);
            // // 第一次：模拟建立连接
            device.ConnectionStatus =
                ConnectionStatus.Connecting;

            Message = "正在连接1号发电机...";
            await Task.Delay(2000);

            // 第二次：模拟采集成功
            GeneratorData data1 = new GeneratorData()
            {
                Voltage = 380.5,
                Current = 125.6,
                Frequency = 50.0,
                RPM = 1500,
                RunStatus = GeneratorRunStatus.Running
            };
            device.UpdateData(data1);
            Message = "1号发电机采集成功";

            await Task.Delay(3000);
            // 第三次：模拟实时数据变化
            GeneratorData data2 = new GeneratorData()
            {
                Voltage = 395.6,
                Current = 130.8,
                Frequency = 50.1,
                RPM = 1502,
                RunStatus = GeneratorRunStatus.Running
            };
            device.UpdateData(data2);
            Message = "实时数据更新成功";

            await Task.Delay(3000);
            // 第四次：模拟通信失败
            device.MarkFailure("读取PLC数据超时");

            Message = "1号发电机通信失败";

            await Task.Delay(3000);

            // 第五次：再次通信失败
            device.MarkFailure("TCP连接失败");

            Message = "连续两次通信失败";

            await Task.Delay(3000);
            // 第六次：模拟等待重连
            device.ConnectionStatus =
               ConnectionStatus.Reconnecting;

            device.NextRetryTime =
                DateTime.Now.AddSeconds(3);

            Message = "等待3秒后重新连接";

            await Task.Delay(3000);
            // 第七次：模拟恢复通信
            GeneratorData data3 = new GeneratorData()
            {
                Voltage = 400.8,
                Current = 128.5,
                //Frequency = 50.0,
                RPM = 1500,
                RunStatus = GeneratorRunStatus.Running
            };

            device.UpdateData(data3);

            Message = "通信恢复，设备模型验证成功";

            SystemStatus = "系统状态：验证完成";

        }

        public async Task TestConnectionAsync() {

            GeneratorDevice? device = DeviceList.FirstOrDefault(
                   item => item.Config.Id == 1
                );

            if (device ==null) {
                Message = "未找到1号发电机";
                return;
            }

            DeviceConfig config = device.Config;

            try
            {
                device.ConnectionStatus = ConnectionStatus.Connecting;

                // 5. 更新WPF界面提示信息
                Message = $"正在连接{config.Name}...";
                SystemStatus = $"目标地址：{config.Ip}:{config.Port}";
                await _tcpTransport.connectAsync(
                    config.Ip,
                    config.Port
                );
                if (_disposed)
                {
                    return;
                }
        

                // 8. TCP连接成功，更新界面提示
                Message =
                    $"{config.Name} TCP连接成功";

                SystemStatus =
                    "TCP已连接，等待Modbus通信验证";


                // 第08步：执行一次真实Modbus TCP通信
                await TestModbusCommunicationAsync(config);

                // 9. 输出调试信息
                Debug.WriteLine(
                    $"{config.Name} TCP连接测试成功"
                );
            }
            catch (SocketException ex)
            {
                if (_disposed)
                {
                    return;
                }
                // 释放本次异常连接
                _tcpTransport.Disconnect();

                device.MarkFailure(ex.Message);

                // 12. 更新界面提示
                Message =
                    $"{config.Name} TCP连接失败";

                SystemStatus =
                    $"Socket异常：{ex.SocketErrorCode}";

            }
            catch (Exception ex ) {
                if (_disposed)
                {
                    return;
                }
                // 更新设备失败状态
                device.MarkFailure(ex.Message);

                Message = "连接过程中发生异常";

                SystemStatus = ex.Message;

                // 输出完整异常信息
                Debug.WriteLine(ex.ToString());
            }
        }
        
        private async Task TestModbusCommunicationAsync(DeviceConfig config) {
            // 1. 创建Modbus TCP请求报文
            byte[] request =
            ModbusRequestBuilder.BuildReadHoldingRegisters(
                transactionId: 1,
                slaveId: checked((byte)config.SlaveId),
                startAddress: config.StartAddress,
                registerCount: config.RegisterCount
            );
            // 第10步：分析Modbus请求报文结构
            AnalyzeModbusFrame(
                request,
                true
            );
            // 2. 输出即将发送的请求报文
            Debug.WriteLine(
                "========== Modbus TCP 通信开始 =========="
            );

            Debug.WriteLine(
                $"设备名称：{config.Name}"
            );

            Debug.WriteLine(
                $"请求报文：{BitConverter.ToString(request).Replace("-", " ")}"
            );

            Debug.WriteLine(
                $"请求长度：{request.Length} 字节"
            );

            // 3. 更新WPF页面提示
            Message = $"正在向{config.Name}发送读取指令";

            SystemStatus = "正在执行Modbus TCP通信";
            // 4. 设置本次测试的收发总超时时间为5秒
            using CancellationTokenSource cts = new(
                TimeSpan.FromSeconds(5)
            );
            try {
                // 5. 异步发送请求报文
                await _tcpTransport.SendAsync(
                    request,
                    cts.Token
                );
                Debug.WriteLine("请求报文发送完成");

                // 6. 先读取响应报文的前6个字节
                byte[] header =
                    await _tcpTransport.ReceiveExactlyAsync(
                        6,
                        cts.Token
                    );

                Debug.WriteLine(
                    $"前6个字节：{BitConverter.ToString(header).Replace("-", " ")}"
                );
                int length =
                   (header[4] << 8) | header[5];

                        Debug.WriteLine(
                            $"Length字段：{length}"
                        );
                // 8. 基本长度检查
                // 防止根据异常长度分配不合理的缓冲区
                if (length < 3 || length > 254)
                {
                    throw new InvalidDataException(
                        $"Modbus响应长度异常：{length}"
                    );
                }
                // 9. 按Length读取剩余数据
                byte[] body =
                    await _tcpTransport.ReceiveExactlyAsync(
                        length,
                        cts.Token
                    );
                Debug.WriteLine(
                    $"剩余数据：{BitConverter.ToString(body).Replace("-", " ")}"
                );
                // 10. 创建完整响应报文数组
                byte[] response = new byte[6 + length];
                // 11. 将前6个字节复制到完整报文
                Array.Copy(
                    header,
                    0,
                    response,
                    0,
                    6
                );
                // 12. 将剩余数据复制到完整报文
                Array.Copy(
                    body,
                    0,
                    response,
                    6,
                    length
                );
                // 第10步新增：分析响应报文
                AnalyzeModbusFrame(
                    response,
                    false
                );
                // 13. 输出完整响应报文
                Debug.WriteLine(
                    $"完整响应：{BitConverter.ToString(response).Replace("-", " ")}"
                );

                Debug.WriteLine(
                    $"响应长度：{response.Length} 字节"
                );
                // 14. 识别功能码03对应的设备异常响应
                if (response[7] == 0x83)
                {
                    throw new InvalidDataException(
                        $"设备返回Modbus异常，异常码：0x{response[8]:X2}"
                    );
                }
                // 15. 核对本次读取5个寄存器的基本响应格式
                //if (response.Length != 19 ||
                //    response[7] != 0x03 ||
                //    response[8] != 0x0A)
                //{
                //    throw new InvalidDataException(
                //        "收到的报文不符合本次读取请求的响应格式"
                //    );
                //}
                // 每个寄存器占用2个字节
                int expectedByteCount =
                    config.RegisterCount * 2;

                // MBAP(7) + 功能码(1)
                // + 数据字节数(1) + 寄存器数据
                int expectedResponseLength =
                    9 + expectedByteCount;

                // 检查实际响应与请求是否匹配
                if (response.Length != expectedResponseLength ||
                    response[7] != 0x03 ||
                    response[8] != expectedByteCount)
                {
                    throw new InvalidDataException(
                        "收到的报文不符合本次读取请求的响应格式"
                    );
                }
                // 16. 如果窗口已经关闭，不再更新界面
                if (_disposed)
                {
                    return;
                }
                // 17. 更新WPF页面提示
                Message =
                    $"{config.Name} Modbus TCP报文收发成功";

                SystemStatus =
                    $"发送 {request.Length} 字节，" +
                    $"接收 {response.Length} 字节，等待数据解析";

                Debug.WriteLine(
                    "========== Modbus TCP 通信完成 =========="
                );
            }

            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
                // 将本次测试超时转换为更容易理解的异常
                throw new TimeoutException(
                    "Modbus TCP收发超时，5秒内未完成通信"
                );
            }
        }
        
        // 第10步：分析Modbus TCP报文结构
        private void AnalyzeModbusFrame(byte[] frame, bool isRequest) {
            // 1. 检查报文是否为null
            ArgumentNullException.ThrowIfNull(frame);
            // 2. 至少需要7字节MBAP和1字节功能码
            if (frame.Length < 8)
            {
                throw new InvalidDataException(
                    "Modbus TCP报文长度不足"
                );
            }
            // 3. 判断当前分析的报文类型
            string frameType =
                isRequest ? "请求报文" : "响应报文";

            Debug.WriteLine(
                $"========== {frameType}结构分析 =========="
            );
            // 4. 提取MBAP Header
            // 获取下标0~6，共7个字节
            byte[] mbap = frame[..7];

            // 5. 提取PDU
            // 从下标7开始获取剩余所有字节
            byte[] pdu = frame[7..];
            // 事务标识，下标0、1
            ushort transactionId =
                BinaryPrimitives.ReadUInt16BigEndian(
                    mbap.AsSpan(0, 2)
                );
            // 协议标识，下标2、3
            ushort protocolId =
                BinaryPrimitives.ReadUInt16BigEndian(
                    mbap.AsSpan(2, 2)
                );

            // 后续数据长度，下标4、5
            ushort length =
                BinaryPrimitives.ReadUInt16BigEndian(
                    mbap.AsSpan(4, 2)
                );

            // 设备标识，下标6
            byte unitId = mbap[6];
            Debug.WriteLine("----- MBAP Header -----");

            Debug.WriteLine(
                $"MBAP数据：{BitConverter.ToString(mbap).Replace("-", " ")}"
            );

            Debug.WriteLine(
                $"MBAP长度：{mbap.Length} 字节"
            );

            Debug.WriteLine(
                $"TransactionId：{transactionId}"
            );

            Debug.WriteLine(
                $"ProtocolId：{protocolId}"
            );

            Debug.WriteLine(
                $"Length：{length}"
            );

            Debug.WriteLine(
                $"UnitId：{unitId}"
            );
            // 7. 检查长度字段与实际报文是否一致
            if (frame.Length != 6 + length)
            {
                throw new InvalidDataException(
                    $"报文长度不匹配，" +
                    $"预期{6 + length}字节，" +
                    $"实际{frame.Length}字节"
                );
            }
            // 8. 解析PDU
            // ==========================
            byte functionCode = pdu[0];

            Debug.WriteLine("----- PDU -----");

            Debug.WriteLine(
                $"PDU数据：{BitConverter.ToString(pdu).Replace("-", " ")}"
            );

            Debug.WriteLine(
                $"PDU长度：{pdu.Length} 字节"
            );

            Debug.WriteLine(
                $"功能码：0x{functionCode:X2}"
            );
            if (isRequest && functionCode == 0x03)
            {
                if (pdu.Length != 5)
                {
                    throw new InvalidDataException(
                        "功能码03请求PDU长度错误"
                    );
                }
                // 起始地址
                ushort startAddress =
                    BinaryPrimitives.ReadUInt16BigEndian(
                        pdu.AsSpan(1, 2)
                    );
                // 寄存器数量
                ushort quantity =
                    BinaryPrimitives.ReadUInt16BigEndian(
                        pdu.AsSpan(3, 2)
                    );

                Debug.WriteLine(
                    $"起始地址：{startAddress}"
                );

                Debug.WriteLine(
                    $"寄存器数量：{quantity}"
                );
            } else if (!isRequest && functionCode == 0x03) {
                // 至少需要功能码和数据字节数字段
                if (pdu.Length < 2)
                {
                    throw new InvalidDataException(
                        "响应PDU长度不足"
                    );
                }
                // 获取寄存器数据的字节数量
                byte byteCount = pdu[1];
                // 检查数据长度
                if (byteCount == 0 ||
                    byteCount % 2 != 0 ||
                    pdu.Length != 2 + byteCount)
                {
                    throw new InvalidDataException(
                        "寄存器数据字节数量异常"
                    );
                }
                // 获取原始寄存器数据
                byte[] registerData = pdu[2..];

                Debug.WriteLine(
                    $"数据字节数量：{byteCount}"
                );

                Debug.WriteLine(
                    $"寄存器数量：{byteCount / 2}"
                );

                Debug.WriteLine(
                    $"寄存器原始数据：" +
                    $"{BitConverter.ToString(registerData).Replace("-", " ")}"
                );

            } else if (!isRequest && functionCode == 0x83)  // 11. 分析功能码03的异常响应
            {
                if (pdu.Length != 2)
                {
                    throw new InvalidDataException(
                        "Modbus异常响应长度错误"
                    );
                }

                byte exceptionCode = pdu[1];

                Debug.WriteLine(
                    $"设备返回异常，异常码：0x{exceptionCode:X2}"
                );
            }
             Debug.WriteLine( $"========== {frameType}分析完成 ==========");

             Debug.WriteLine("");
        }



        public void Dispose()
        {
            // 防止重复释放
            if (_disposed)
            {
                return;
            }

            // 标记当前对象已经释放
            _disposed = true;

            // 调用TcpTransport中的Dispose方法
            _tcpTransport.Dispose();
        }
  
    }
    
}
