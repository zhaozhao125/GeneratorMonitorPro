using System;
using System.Collections.Generic;
using System.Text;

namespace GeneratorMonitorPro.Communication.Protocol
{
    public sealed class TransactionIdGenerator
    {
        private ushort _currentId = 0;
        private readonly object _lock = new object();
        public ushort Next() {
            // 同一时刻只允许一个线程生成编号
            lock (_lock) {
                if (_currentId == ushort.MaxValue)
                {
                    _currentId = 1;
                }
                else
                {
                    _currentId++;
                }
                return _currentId;
            }
 
        }
    }
}
