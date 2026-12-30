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
using System.Threading;
using System.Threading.Tasks;
using System.Linq;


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

        // 第20步新增
        // 当前单次采集任务的取消令牌源
        private CancellationTokenSource? _collectionCts;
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



        /// <summary>
        /// 测试1号发电机TCP连接及Modbus数据采集
        /// </summary>
        public async Task TestConnectionAsync()
        {
            // 1. 检查ViewModel是否已经释放
            ObjectDisposedException.ThrowIf(
                _disposed,
                this
            );

            // 2. 防止重复启动采集
            if (_collectionCts != null)
            {
                Message = "当前正在采集，请勿重复操作";
                return;
            }

            // 3. 查找1号发电机
            GeneratorDevice? device =
                DeviceList.FirstOrDefault(
                    item => item.Config.Id == 1
                );

            if (device == null)
            {
                Message = "未找到1号发电机";
                return;
            }

            // 4. 获取设备配置
            DeviceConfig config = device.Config;



            // 【第20步新增】
            // 5. 创建本次采集任务的取消令牌源
            using CancellationTokenSource cts = new CancellationTokenSource();

            // 保存到成员变量
            // 方便其他方法发出取消请求
            _collectionCts = cts;

            // 获取取消令牌
            CancellationToken token = cts.Token;
            // 【第25步新增】保存心跳检测任务
            Task? heartbeatTask = null;

            // 标记采集是否因通信异常而结束
            bool communicationFailed = false;


            try
            {
           
                // 6. 标记设备正在连接
                device.MarkConnecting();
                // 【第25步新增】启动独立心跳检测任务
                heartbeatTask = HeartbeatLoopAsync(device, token);

                Message =
                    $"正在连接{config.Name}...";

                SystemStatus =
                    $"目标地址：{config.Ip}:{config.Port}";

                // 【第20步修改】
                // 7. 建立TCP连接，并传入外部取消令牌
                await _tcpTransport.connectAsync(
                    config.Ip,
                    config.Port,
                    cancellationToken: token
                );

                // 8. 检查是否已经取消
                token.ThrowIfCancellationRequested();

                // 9. 防止窗口已经关闭
                if (_disposed)
                {
                    return;
                }

                // 10. TCP连接成功
                Message =
                    $"{config.Name} TCP连接成功";

                SystemStatus =
                    "准备采集发电机运行数据";

  

                // 11. 执行一次发电机数据采集
                await CollectLoopAsync(device, token);
            }
            // 【第20步新增】
            // 16. 外部主动取消
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {

                Debug.WriteLine(
                    $"[15] 当前外部令牌状态：{token.IsCancellationRequested}"
                );

                if (_disposed)
                {
                    return;
                }

                // 清理本次通信连接
                _tcpTransport.Disconnect();

                // 标记设备主动断开
                device.MarkDisconnected();

                Message =
                    $"{config.Name} 采集已取消";

                SystemStatus = "系统状态：已取消";

             }
            // 【第20步新增】
            // 17. 通信超时
            catch (TimeoutException ex)
            {
                communicationFailed = true;
                HandleCommunicationFailure(
                 device,
                 ex,
                 $"{config.Name} 通信超时"
             );
            }
            // 18. Socket网络异常
            catch (SocketException ex)
            {

                communicationFailed = true;
                Debug.WriteLine(
                    $"[Socket错误码] {ex.SocketErrorCode}"
                );

                HandleCommunicationFailure(
                    device,
                    ex,
                    $"{config.Name} TCP连接失败"
                );
            }


            // 20. Modbus报文校验异常
            catch (InvalidDataException ex)
            {
                communicationFailed = true;
                HandleCommunicationFailure(
                    device,
                    ex,
                    $"{config.Name} 响应报文校验失败"
                );
            }

            // 21. TCP数据流读写异常
            catch (IOException ex)
            {
                communicationFailed = true;
                if (ex.InnerException is SocketException socketEx)
                {
                    Debug.WriteLine(
                        $"[Socket错误码] {socketEx.SocketErrorCode}"
                    );
                }

                HandleCommunicationFailure(
                    device,
                    ex,
                    $"{config.Name} TCP读写异常"
                );
            }

            // 22. 未知程序异常
            catch (Exception ex)
            {
                if (_disposed)
                {
                    return;
                }

                Debug.WriteLine($"[未知异常] {ex}");

                // 保留原始异常，避免将程序BUG误判为设备故障
                throw;
            }
            finally
            {
                try
                {
                    // 通信异常导致采集退出时
                    // 保留心跳检测，直到设备离线或用户取消
                    if (communicationFailed &&
                        !_disposed &&
                        !token.IsCancellationRequested)
                    {
                        Debug.WriteLine(
                            "[心跳检测] 采集异常结束，等待离线判断"
                        );

                        // 等待现有心跳任务将设备判定为离线
                        while (device.ConnectionStatus != ConnectionStatus.Offline &&
                               !token.IsCancellationRequested &&
                               !_disposed &&
                               heartbeatTask != null &&
                               !heartbeatTask.IsCompleted)
                        {
                            await Task.Delay(200, token);
                        }
                    }
                }
                catch (OperationCanceledException)
                    when (token.IsCancellationRequested)
                {
                    Debug.WriteLine(
                        "[心跳检测] 用户取消等待"
                    );
                }
                finally
                {
                    // 1. 通知心跳任务停止
                    cts.Cancel();

                    try
                    {
                        // 2. 等待心跳任务退出
                        if (heartbeatTask != null)
                        {
                            await heartbeatTask;
                        }
                    }
                    finally
                    {
                        // 3. 清空取消令牌源引用
                        if (ReferenceEquals(_collectionCts, cts))
                        {
                            _collectionCts = null;
                        }

                        Debug.WriteLine(
                            "[MainViewModel] 采集和心跳任务全部结束"
                        );
                    }
                }
            }
        }

        /// <summary>
        /// 独立心跳检测任务
        /// </summary>
        private async Task HeartbeatLoopAsync(
            GeneratorDevice device,
            CancellationToken token
        )
        {
            Debug.WriteLine(
                $"[心跳检测] {device.Config.Name} 开始检测"
            );

            // 创建心跳定时器，每秒执行一次
            using PeriodicTimer timer =
                new PeriodicTimer(
                    TimeSpan.FromSeconds(1)
                );

            try
            {
                while (await timer.WaitForNextTickAsync(token))
                {
                    // 1. 检查窗口是否关闭
                    if (_disposed)
                    {
                        return;
                    }

                    // 2. 保存检查前的设备状态
                    ConnectionStatus previousStatus =
                        device.ConnectionStatus;

                    // 3. 执行离线判断
                    device.CheckOffline();

                    // 4. 打印心跳检测信息
                    Debug.WriteLine(
                        $"[心跳检测] {device.Config.Name} " +
                        $"当前状态：{device.ConnectionStatus} " +
                        $"无响应次数：{device.NoResponseCount} " +
                        $"最后响应时间：{device.LastResponseTime:HH:mm:ss}"
                    );

                    // 5. 判断是否刚刚进入离线状态
                    if (previousStatus != ConnectionStatus.Offline &&
                        device.ConnectionStatus == ConnectionStatus.Offline)
                    {
                        Debug.WriteLine(
                            $"[设备离线] {device.Config.Name}"
                        );

                        Message =
                            $"{device.Config.Name} 已离线";
                    }
                }
            }
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
                Debug.WriteLine(
                    $"[心跳检测] {device.Config.Name} 已取消"
                );
            }
            finally
            {
                Debug.WriteLine(
                    $"[心跳检测] {device.Config.Name} 检测结束"
                );
            }
        }
        private async Task CollectLoopAsync(
            GeneratorDevice device,
            CancellationToken token
        )
        {
            Debug.WriteLine(
                $"[周期采集] {device.Config.Name} 开始采集"
            );

            // 创建1秒周期定时器
            using PeriodicTimer timer =
                new PeriodicTimer(
                    TimeSpan.FromSeconds(1)
                );

            do
            {
                // 1. 检查取消状态
                token.ThrowIfCancellationRequested();

                // 2. 检查窗口是否关闭
                if (_disposed)
                {
                    return;
                }

                try
                {
                    // 3. 打印采集开始时间
                    Debug.WriteLine(
                        $"[采集开始时间] {DateTime.Now:HH:mm:ss.fff}"
                    );

                    // 4. 执行单次采集
                    await CollectOnceAsync(device, token);
                }
                catch (ModbusDeviceException ex)
                {
                    // 外部取消时优先结束采集
                    token.ThrowIfCancellationRequested();

                    if (_disposed)
                    {
                        return;
                    }

                    // 5. 设备仍然具有响应能力
                    device.MarkResponse();

                    // 6. 打印设备异常信息
                    Debug.WriteLine(
                        $"[设备异常] 异常码：0x{ex.ExceptionCode:X2}"
                    );

                    // 7. 记录采集失败，但保留TCP连接
                    HandleCommunicationFailure(
                        device,
                        ex,
                        $"{device.Config.Name} 返回Modbus设备异常",
                        disconnect: false
                    );
                }

            }
            // 8. 等待下一个采集周期
            while (await timer.WaitForNextTickAsync(token));
        }

        /// <summary>
        /// 执行一次发电机数据采集
        /// </summary>
        private async Task CollectOnceAsync(
            GeneratorDevice device,
            CancellationToken token
        )
        {
            // 1. 检查是否取消采集
            token.ThrowIfCancellationRequested();

            // 2. 获取设备配置
            DeviceConfig config = device.Config;

            Debug.WriteLine(
                $"[开始采集] {config.Name}"
            );

            // 3. 执行Modbus通信，获取发电机数据
            GeneratorData data =
                await TestModbusCommunicationAsync(
                    config,
                    token
                );

            // 4. 检查通信期间是否发生取消
            token.ThrowIfCancellationRequested();

            // 5. 防止窗口已经关闭
            if (_disposed)
            {
                return;
            }

            // 6. 更新设备数据
            device.UpdateData(data);

            // 7. 更新页面提示信息
            Message =
                $"{config.Name} 数据采集成功";

            // 8. 更新底部状态栏
            SystemStatus =
                $"电压：{data.Voltage:F1} V，" +
                $"电流：{data.Current:F1} A，" +
                $"频率：{data.Frequency:F1} Hz，" +
                $"转速：{data.RPM} RPM";

            // 9. 打印采集完成信息
            Debug.WriteLine(
                $"[采集完成] {config.Name} " +
                $"电压：{data.Voltage:F1} V " +
                $"采集时间：{data.CollectTime:HH:mm:ss.fff}"
            );
        }
        private async Task<GeneratorData> TestModbusCommunicationAsync(
            DeviceConfig config,
            CancellationToken cancellationToken)
        {

            // 1. 检查外部是否已经请求取消
            cancellationToken.ThrowIfCancellationRequested();
            // 1. 获取设备通信参数
            byte slaveId =
                checked((byte)config.SlaveId);

            ushort startAddress =
                config.StartAddress;

            ushort registerCount =
                config.RegisterCount;



            // 2. 更新WPF页面提示
            Message =
                $"正在读取{config.Name}的数据";

            SystemStatus =
                "正在执行Modbus TCP通信";

            // 3. 设置统一的5秒收发超时
            using CancellationTokenSource timeoutCts =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(5)
                );
            // 5. 将外部取消和整体收发超时关联
            using CancellationTokenSource linkedCts =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    timeoutCts.Token
                );

            // 获取联合取消令牌
            CancellationToken linkedToken =
                linkedCts.Token;
            try
            {
                Debug.WriteLine(
                     "[03] 已进入TestModbusCommunicationAsync方法"
                 );

                Debug.WriteLine(
                    $"[04] 外部取消状态：{cancellationToken.IsCancellationRequested}"
                );

                Debug.WriteLine(
                    $"[05] 内部超时状态：{timeoutCts.IsCancellationRequested}"
                );

                Debug.WriteLine(
                    $"[06] 联合取消状态：{linkedToken.IsCancellationRequested}"
                );

                Debug.WriteLine(
                    "[07] 开始模拟Modbus通信等待10秒"
                );

   

                Debug.WriteLine(
                    "[08] 模拟等待10秒正常结束"
                );


                // 4. 发送功能码03请求
                (ushort transactionId, byte[] request) =
                    await _modbusClient
                        .SendReadHoldingRegistersAsync(
                            slaveId: slaveId,
                            startAddress: startAddress,
                            registerCount: registerCount,
                            cancellationToken: linkedToken
                        );


                linkedToken.ThrowIfCancellationRequested();

                // 6. 第14步新增
                // 动态读取一条完整的Modbus TCP响应
                byte[] response =
                    await _modbusClient.ReceiveResponseAsync(
                        linkedToken
                    );


                ModbusResponseValidator.ValidateReadHoldingRegisters(
                      request,
                      response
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
                
                // 10. 输出每个寄存器的原始值
  
                // 11. 将寄存器原始值转换为发电机业务数据
                GeneratorData data =
                    GeneratorDataParser.Parse(
                        registers
                    );


                return data;
            }
            // 16. 外部主动取消
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {


                Debug.WriteLine(
                    "[09] 进入Modbus外部主动取消catch"
                );

                Debug.WriteLine(
                    $"[10] 外部取消状态：{cancellationToken.IsCancellationRequested}"
                );

                Debug.WriteLine(
                    $"[11] 内部超时状态：{timeoutCts.IsCancellationRequested}"
                );

                Debug.WriteLine(
                    $"[12] 联合取消状态：{linkedToken.IsCancellationRequested}"
                );

                Debug.WriteLine(
                    "[13] 准备将取消异常继续抛给TestConnectionAsync"
                );


                // 保留取消异常，交给上层处理
                throw;
            }
            catch (OperationCanceledException ex)
                when (timeoutCts.IsCancellationRequested)
            {
                      Debug.WriteLine(
                       "[Modbus] 整体收发超时"
                   );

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


            } else if (!isRequest && functionCode == 0x83)  // 11. 分析功能码03的异常响应
            {
                if (pdu.Length != 2)
                {
                    throw new InvalidDataException(
                        "Modbus异常响应长度错误"
                    );
                }

                byte exceptionCode = pdu[1];

            }

        }


        /// <summary>
        /// 统一处理设备通信失败
        /// </summary>
        private void HandleCommunicationFailure(
            GeneratorDevice device,
            Exception ex,
            string message,
            bool disconnect = true
        )
        {
            // 1. 防止窗口已经关闭
            if (_disposed)
            {
                return;
            }

            // 2. 根据需要断开TCP连接
            if (disconnect)
            {
                _tcpTransport.Disconnect();
            }

            // 3. 记录设备通信失败
            device.MarkFailure(ex.Message);

            // 4. 记录未收到有效响应的情况
            if (ex is TimeoutException ||
                ex is SocketException ||
                ex is IOException)
            {
                device.MarkNoResponse();
            }

            // 5. 打印设备当前状态
            Debug.WriteLine(
                $"[心跳检测] {device.Config.Name} " +
                $"采集失败次数：{device.FailureCount}，" +
                $"连续无响应次数：{device.NoResponseCount}，" +
                $"通信状态：{device.ConnectionStatus}"
            );

            // 4. 更新页面提示
            Message = message;

            // 5. 更新底部状态栏
            SystemStatus = ex.Message;

            // 6. 打印完整异常信息
            Debug.WriteLine(
                $"[通信异常] {device.Config.Name}"
            );

            Debug.WriteLine(
                $"[异常类型] {ex.GetType().Name}"
            );

            Debug.WriteLine(
                $"[异常详情] {ex}"
            );
        }




        /// <summary>
        /// 第20步：测试外部主动取消TCP连接
        /// </summary>
        /// <summary>
        /// 主动取消当前正在执行的采集任务
        /// </summary>
        public void CancelCollection()
        {
            // 1. 获取当前采集任务的取消令牌源
            CancellationTokenSource? cts = _collectionCts;

            // 2. 当前没有采集任务，直接返回
            if (cts == null)
            {
                return;
            }

            // 3. 防止重复取消
            if (cts.IsCancellationRequested)
            {
                return;
            }

            Debug.WriteLine(
                "[MainViewModel] 正在取消采集任务"
            );

            // 4. 发出取消请求
            cts.Cancel();
        }

        public void Dispose()
        {
            // 1. 防止重复释放
            if (_disposed)
            {
                return;
            }

            // 2. 标记当前ViewModel已经释放
            _disposed = true;

            // 3. 通知正在执行的采集任务取消
            CancelCollection();

            // 4. 释放TCP通信资源
            _tcpTransport.Dispose();

            Debug.WriteLine(
                "[MainViewModel] 通信资源已经释放"
            );
        }
  
    }
    
}
