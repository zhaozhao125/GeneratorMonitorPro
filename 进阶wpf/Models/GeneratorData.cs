using GeneratorMonitorPro.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeneratorMonitorPro.Models
{
    public class GeneratorData
    {
        public double Voltage { get; init; }
        public double Current { get; init; }
        public double Frequency { get; init; }
        public int RPM { get; init; }
        public GeneratorRunStatus RunStatus { get; init; }
           = GeneratorRunStatus.Unknown;
        public DateTime CollectTime { get; init; }
           = DateTime.Now;
    }
}
