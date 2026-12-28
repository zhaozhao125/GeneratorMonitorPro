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
using GeneratorMonitorPro.Communication.Clients;
using GeneratorMonitorPro.Communication.Exceptions;
using GeneratorMonitorPro.Services;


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
        // Modbus TCP事务编号生成器
        private readonly TransactionIdGenerator  _transactionIdGenerator = new TransactionIdGenerator();
        // Modbus TCP通信客户端
        private readonly ModbusTcpClient _modbusClient;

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
            // 创建Modbus TCP通信客户端
            _modbusClient = new ModbusTcpClient(
                _tcpTransport,
                _transactionIdGenerator
            );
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

                SystemStatus =   "准备采集发电机运行数据";


                // 第08步：执行一次真实Modbus TCP通信
                //await TestModbusCommunicationAsync(config);
                GeneratorData data = await TestModbusCommunicationAsync(config);

                // 7. 防止异步通信期间窗口关闭
                if (_disposed)
                {
                    return;
                }
                device.UpdateData(data);
                Message =  $"{config.Name} 数据采集成功";
                // 10. 更新底部状态栏
                SystemStatus =
                    $"电压：{data.Voltage:F1} V，" +
                    $"电流：{data.Current:F1} A，" +
                    $"频率：{data.Frequency:F1} Hz，" +
                    $"转速：{data.RPM} RPM";

                // 9. 输出调试信息
                Debug.WriteLine(
                     $"[MainViewModel] " +
                     $"{config.Name} 页面数据更新完成"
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
            catch (ModbusDeviceException ex)
            {
                // 窗口已经关闭时不再更新UI
                if (_disposed)
                {
                    return;
                }

                Debug.WriteLine(
                    "========== Modbus设备异常 =========="
                );

                Debug.WriteLine(
                    $"设备地址：{ex.SlaveId}"
                );

                Debug.WriteLine(
                    $"事务编号：{ex.TransactionId}"
                );

                Debug.WriteLine(
                    $"功能码：0x{ex.FunctionCode:X2}"
                );

                Debug.WriteLine(
                    $"异常码：0x{ex.ExceptionCode:X2}"
                );

                Debug.WriteLine(ex.Message);

                // 记录本次读取失败
                device.MarkFailure(ex.Message);

                // 更新页面提示
                Message =
                    $"{config.Name} 返回Modbus设备异常";

                SystemStatus = ex.Message;
            }

            // 捕获报文结构错误
            catch (InvalidDataException ex)
            {
                if (_disposed)
                {
                    return;
                }

                // 当前报文不可信，清理连接
                _tcpTransport.Disconnect();

                // 记录本次通信失败
                device.MarkFailure(ex.Message);

                Message =
                    $"{config.Name} 响应报文校验失败";

                SystemStatus = ex.Message;

                Debug.WriteLine(
                    $"[报文校验异常] {ex.Message}"
                );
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

       
            }
        }


        private async Task<GeneratorData> TestModbusCommunicationAsync(
            DeviceConfig config)
        {
            // 1. 获取设备通信参数
            byte slaveId =
                checked((byte)config.SlaveId);

            ushort startAddress =
                config.StartAddress;

            ushort registerCount =
                config.RegisterCount;

            Debug.WriteLine(
                "========== Modbus TCP通信开始 =========="
            );

            Debug.WriteLine(
                $"设备名称：{config.Name}"
            );

            // 2. 更新WPF页面提示
            Message =
                $"正在读取{config.Name}的数据";

            SystemStatus =
                "正在执行Modbus TCP通信";

            // 3. 设置统一的5秒收发超时
            using CancellationTokenSource cts =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(5)
                );

            try
            {
                // 4. 发送功能码03请求
                (ushort transactionId, byte[] request) =
                    await _modbusClient
                        .SendReadHoldingRegistersAsync(
                            slaveId: slaveId,
                            startAddress: startAddress,
                            registerCount: registerCount,
                            cancellationToken: cts.Token
                        );

         

                // 6. 第14步新增
                // 动态读取一条完整的Modbus TCP响应
                byte[] response =
                    await _modbusClient.ReceiveResponseAsync(
                        cts.Token
                    );
                Debug.WriteLine( "========== 开始校验响应报文 ==========" );

                ModbusResponseValidator.ValidateReadHoldingRegisters(
                      request,
                      response
                  );
                // 8. 能够执行到这里，表示校验全部通过
                Debug.WriteLine(
                    $"[Validator] 事务编号：{transactionId}，校验通过"
                );

                Debug.WriteLine(
                    "[Validator] ProtocolId校验通过"
                );

                Debug.WriteLine(
                    "[Validator] Length校验通过"
                );

                Debug.WriteLine(
                    "[Validator] UnitId校验通过"
                );

                Debug.WriteLine(
                    "[Validator] FunctionCode校验通过"
                );

                Debug.WriteLine(
                    "[Validator] ByteCount校验通过"
                );

                Debug.WriteLine(
                    "[Validator] 完整响应报文校验通过"
                );
                // 5. 分析请求报文
                AnalyzeModbusFrame(
                    request,
                    true
                );
                // 9. 将完整响应报文转换为ushort数组
                ushort[] registers =
                    ModbusResponseParser
                        .ParseHoldingRegisters(
                            response
                        );
                Debug.WriteLine(  "========== 寄存器解析结果 =========="  );
                // 10. 输出每个寄存器的原始值
                for (int i = 0; i < registers.Length; i++)
                {
                    Debug.WriteLine(
                        $"寄存器地址：{startAddress + i}，" +
                        $"原始值：{registers[i]}"
                    );
                }
                // 11. 将寄存器原始值转换为发电机业务数据
                GeneratorData data =
                    GeneratorDataParser.Parse(
                        registers
                    );

                Debug.WriteLine(
              "========== 发电机运行数据 =========="
          );

                // 12. 输出解析后的业务数据
                Debug.WriteLine(
                    $"电压：{data.Voltage:F1} V"
                );

                Debug.WriteLine(
                    $"电流：{data.Current:F1} A"
                );

                Debug.WriteLine(
                    $"频率：{data.Frequency:F1} Hz"
                );

                Debug.WriteLine(
                    $"转速：{data.RPM} RPM"
                );

                Debug.WriteLine(
                    $"运行状态：{data.RunStatus}"
                );

                Debug.WriteLine(
                    $"采集时间：{data.CollectTime:yyyy-MM-dd HH:mm:ss}"
                );

                Debug.WriteLine(
                    "========== 数据解析完成 =========="
                );

                return data;
            }
            catch (OperationCanceledException)
                when (cts.IsCancellationRequested)
            {
                throw new TimeoutException(
                    "Modbus TCP通信超时，5秒内未完成收发"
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
