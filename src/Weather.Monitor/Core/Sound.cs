using System;
using GHIElectronics.TinyCLR.Devices.Pwm;
using GHIElectronics.TinyCLR.Pins;

namespace Weather.Monitor.Core
{
    /// <summary>
    /// Buzzer on-board FEZ Portal (PB1, PWM Controller3). Non-blocking: nada dihentikan
    /// oleh <see cref="Update"/> yang dipanggil dari loop utama.
    /// </summary>
    internal static class Sound
    {
        public static bool Enabled = true;
        public static bool Available;

        static PwmController controller;
        static PwmChannel channel;
        static long stopAt;
        static int[] sequence;     // pasangan (frekuensi, durasi ms); frekuensi 0 = jeda
        static int seqIndex;

        public static void Init()
        {
            try
            {
                controller = PwmController.FromName(SC20260.Timer.Pwm.Controller3.Id);
                channel = controller.OpenChannel(SC20260.Timer.Pwm.Controller3.PB1);
                Available = true;
            }
            catch
            {
                Available = false;
            }
        }

        public static void Tone(int frequency, int durationMs)
        {
            sequence = null;
            StartTone(frequency, durationMs);
        }

        /// <summary>Mainkan urutan nada: Play(440,100, 0,50, 880,100 ...)</summary>
        public static void Play(params int[] freqAndDuration)
        {
            if (!Available || !Enabled || freqAndDuration == null || freqAndDuration.Length < 2) return;
            sequence = freqAndDuration;
            seqIndex = 0;
            NextInSequence();
        }

        static void NextInSequence()
        {
            if (sequence == null || seqIndex + 1 >= sequence.Length)
            {
                sequence = null;
                Stop();
                return;
            }
            int f = sequence[seqIndex];
            int d = sequence[seqIndex + 1];
            seqIndex += 2;
            StartTone(f, d);
        }

        static void StartTone(int frequency, int durationMs)
        {
            if (!Available || !Enabled) return;
            try
            {
                stopAt = Hardware.Millis + durationMs;
                if (frequency <= 0)
                {
                    if (channel.IsStarted) channel.Stop();
                    return;
                }
                controller.SetDesiredFrequency(frequency);
                channel.SetActiveDutyCyclePercentage(0.5);
                if (!channel.IsStarted) channel.Start();
            }
            catch
            {
                Available = false;
            }
        }

        public static void Stop()
        {
            if (!Available) return;
            try { if (channel.IsStarted) channel.Stop(); } catch { }
        }

        public static void Update()
        {
            if (!Available) return;
            if (Hardware.Millis < stopAt) return;
            if (sequence != null) NextInSequence();
            else Stop();
        }

        // ---- efek siap pakai ----
        public static void Click() => Tone(1800, 12);
        public static void Pop() => Tone(900, 25);
        public static void Hit() => Tone(320, 30);
        public static void Score() => Play(1046, 50, 1568, 70);
        public static void Win() => Play(523, 90, 659, 90, 784, 90, 1046, 220);
        public static void Lose() => Play(392, 120, 330, 120, 262, 260);
        public static void Warning() => Play(660, 80, 0, 60, 660, 80);
    }
}
