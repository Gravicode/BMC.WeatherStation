using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UDPServer
{
    public class ObjMoteTx
    {
        public Tx tx { get; set; }
    }

    public class Tx
    {
        public string moteeui { get; set; }
        public string txmsgid { get; set; }
        public int trycount { get; set; }
        public bool txsynch { get; set; }
        public bool ackreq { get; set; }
        public Userdata userdata { get; set; }
    }

    public class Userdata
    {
        public int port { get; set; }
        public string payload { get; set; }
    }
    /// <summary>Sama dengan SensorData di firmware BMC.WeatherStation.</summary>
    public class SensorData
    {
        public double WindSpeedAverage { get; set; }
        public double WindDirection { get; set; }
        public double WindSpeedMax { get; set; }
        public double RainfallOneHour { get; set; }
        public double RainfallOneDay { get; set; }
        public double Temperature { get; set; }
        public double Humidity { get; set; }
        public double BarPressure { get; set; }
    }
}
