using Newtonsoft.Json;
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace UDPServer
{
    /// <summary>
    /// Simulator gateway LoRa: mengirim paket UDP berformat sama dengan gateway asli
    /// ({ rx: { moteeui, userdata: { payload: base64(hex(SensorData JSON)) }, gwrx: [...] } })
    /// ke Weather.Monitor (FEZ Portal) di port 8888.
    ///
    /// Pemakaian: dotnet run --project src/UDPServer -- &lt;ip-fez-portal&gt; [interval-ms]
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            string ip = args.Length > 0 ? args[0] : "192.168.1.43";
            int interval = args.Length > 1 ? int.Parse(args[1]) : 3000;
            var endPoint = new IPEndPoint(IPAddress.Parse(ip), 8888);
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            var rnd = new Random();
            Console.WriteLine($"Simulator gateway -> {endPoint}, tiap {interval} ms. Ctrl+C untuk berhenti.");

            for (int seq = 0; ; seq++)
            {
                double t = seq * 0.15;
                var sensor = new SensorData
                {
                    Temperature = Math.Round(27 + 4 * Math.Sin(t) + rnd.NextDouble() * 0.4, 2),
                    Humidity = Math.Round(70 + 15 * Math.Sin(t * 0.7 + 1)),
                    BarPressure = Math.Round(1009 + 3 * Math.Sin(t * 0.3), 1),
                    WindSpeedAverage = Math.Round(Math.Abs(3 + 2.5 * Math.Sin(t * 1.3)), 2),
                    WindDirection = Math.Round((180 + 120 * Math.Sin(t * 0.4) + 360) % 360),
                    RainfallOneHour = Math.Round(Math.Max(0, 2 * Math.Sin(t * 0.5)), 2),
                    RainfallOneDay = Math.Round(12 + t, 2),
                };
                sensor.WindSpeedMax = Math.Round(sensor.WindSpeedAverage + 1.5, 2);

                // encoding sama seperti firmware: tiap karakter JSON -> 2 digit hex uppercase
                string json = JsonConvert.SerializeObject(sensor);
                var hex = new StringBuilder();
                foreach (char c in json) hex.Append(((int)c).ToString("X2"));
                string payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(hex.ToString()));

                var packet = new
                {
                    rx = new
                    {
                        moteeui = "00000000AAABBBDD",
                        userdata = new { seqno = seq, port = 1, payload, motetx = new { freq = 868.1, modu = "LORA", datr = "SF7BW125", codr = "4/5" } },
                        gwrx = new[] { new { time = DateTime.UtcNow.ToString("o"), chan = 0, rfch = 0, rssi = -60 - rnd.Next(40), lsnr = Math.Round(5 + rnd.NextDouble() * 5, 1) } }
                    }
                };
                byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(packet));
                try
                {
                    socket.SendTo(bytes, endPoint);
                    Console.WriteLine($"#{seq} kirim {bytes.Length} byte: {json}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("error -> " + ex.Message);
                }
                Thread.Sleep(interval);
            }
        }
    }
}
