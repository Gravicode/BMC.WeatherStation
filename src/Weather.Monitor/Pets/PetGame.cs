using System;
using System.Collections;
using System.Text;
using Weather.Monitor.Core;
using Weather.Monitor.Services;

namespace Weather.Monitor.Pets
{
    /// <summary>Catatan pet generasi sebelumnya (untuk kenangan / silsilah).</summary>
    internal class Ancestor
    {
        public string Name;
        public Species Species;
        public double AgeSec;
        public int Generation;
        public string Cause;
    }

    /// <summary>
    /// Simulasi virtual pet: kebutuhan menurun seiring waktu, siklus hidup Telur → Bayi → Anak →
    /// Remaja → Dewasa → Tua → mati → lahir kembali. Waktu tetap berjalan saat layar lain dibuka
    /// (dihitung ulang saat kembali) dan, bila jam sudah sinkron SNTP, juga saat board mati.
    /// </summary>
    internal static class PetGame
    {
        public static Pet Current;
        public static readonly int[] Scales = { 1, 10, 60, 300 };
        public static int TimeScale = 1;
        public static readonly ArrayList Ancestors = new ArrayList();

        /// <summary>Pemberitahuan untuk layar pet (menetas, naik tahap, sakit, ...).</summary>
        public static readonly Queue Notices = new Queue();

        const double MaxCatchUpSec = 24 * 3600;     // maksimal "waktu pet" yang dikejar sekaligus
        const int MaxAncestors = 8;

        static bool loaded;
        static long lastMs = -1;
        static long nextSave;
        static long pendingOfflineUtc;              // menunggu jam sinkron untuk menghitung waktu offline
        static int alarmMask;                       // kebutuhan yang sudah dihitung sebagai "care mistake"

        public static bool HasLivePet => Current != null && !Current.Dead;

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            lastMs = Hardware.Millis;
            try
            {
                string text = PetStorage.Load();
                if (text == null) return;
                Current = Pet.Deserialize(text);
                ParseExtras(text);
                if (Current != null && Current.SavedUtcTicks > 0) pendingOfflineUtc = Current.SavedUtcTicks;
            }
            catch
            {
                Current = null;
            }
        }

        // ------------------------------------------------------------------ waktu

        /// <summary>Majukan simulasi sesuai waktu nyata sejak panggilan terakhir. Aman dipanggil tiap frame.</summary>
        public static void Tick()
        {
            EnsureLoaded();
            long now = Hardware.Millis;
            long dt = now - lastMs;
            lastMs = now;
            if (Current == null || dt <= 0) return;

            // waktu saat board mati (butuh jam SNTP)
            if (pendingOfflineUtc > 0 && TimeService.Synced)
            {
                long off = DateTime.UtcNow.Ticks - pendingOfflineUtc;
                pendingOfflineUtc = 0;
                if (off > 0)
                {
                    double petSec = off / 10000000.0 * TimeScale;
                    if (petSec > 120) Notice("Selama kamu pergi: " + DurText(petSec / TimeScale));
                    Advance(petSec);
                }
            }

            Advance(dt / 1000.0 * TimeScale);

            if (now >= nextSave)
            {
                nextSave = now + 60000;
                Save();
            }
        }

        static void Advance(double petSec)
        {
            if (petSec > MaxCatchUpSec) petSec = MaxCatchUpSec;
            while (petSec > 0 && Current != null && !Current.Dead)
            {
                double step = petSec > 60 ? 60 : petSec;
                Simulate(Current, step);
                petSec -= step;
            }
        }

        static void Simulate(Pet p, double s)
        {
            Stage before = p.Stage;
            p.AgeSec += s;
            Stage after = p.Stage;
            if (before != after) StageChanged(p, before, after);
            if (after == Stage.Egg) return;

            double h = s / 3600.0;
            double m = after == Stage.Baby ? 1.5 : (after == Stage.Elder ? 1.2 : 1.0);
            int pers = p.Personality;
            bool sleep = p.Asleep;
            double sleepK = sleep ? 0.4 : 1.0;

            p.Hunger -= 12 * h * m * sleepK * (pers == 1 ? 1.4 : 1);
            p.Thirst -= 15 * h * m * sleepK;
            if (sleep)
            {
                p.Energy += 28 * h;
                if (p.Energy >= 100)
                {
                    p.Energy = 100;
                    p.Asleep = false;
                    Notice(p.Name + " bangun dengan segar!");
                }
            }
            else
            {
                p.Energy -= 9 * h * m * (pers == 2 ? 1.4 : 1);
                if (p.Energy <= 0)
                {
                    p.Energy = 0;
                    p.Asleep = true;
                    p.Happy -= 10;
                    p.CareMistakes++;
                    Notice(p.Name + " ketiduran karena kelelahan...");
                }
            }
            p.Hygiene -= (7 + 4 * p.Poop) * h * (pers == 3 ? 0.6 : 1);
            if (!sleep)
            {
                double moodK = pers == 5 ? 1.4 : (pers == 0 ? 0.6 : 1);
                p.Happy -= (9 * moodK + (p.Sick ? 6 : 0) + p.Poop * 3) * h;
            }

            // kotoran
            if (!sleep)
            {
                p.PoopTimer -= s;
                if (p.PoopTimer <= 0)
                {
                    p.PoopTimer = (after == Stage.Baby ? 1.2 : 2.5) * 3600 + Mathx.Rand(3600);
                    if (p.Poop < 4) { p.Poop++; Notice(p.Name + " pup! Ketuk untuk membersihkan."); }
                }
            }

            // sakit
            int risk = (p.Hygiene < 20 ? 1 : 0) + (p.Poop >= 3 ? 1 : 0) + (p.Hunger < 10 ? 1 : 0) + (p.Thirst < 10 ? 1 : 0);
            if (!p.Sick && risk > 0 && Mathx.RandD() < risk * 0.25 * h)
            {
                p.Sick = true;
                Notice(p.Name + " sakit! Beri obat.");
            }

            // kesehatan
            double dmg = 0;
            if (p.Sick) dmg += 6;
            if (p.Hunger <= 0) dmg += 10;
            if (p.Thirst <= 0) dmg += 12;
            if (p.Happy <= 0) dmg += 3;
            if (dmg > 0) p.Health -= dmg * h;
            else p.Health += 4 * h;

            ClampAll(p);
            CountMistakes(p);

            // kematian
            double life = p.Lifespan - p.CareMistakes * 1800;
            if (life < Pet.AdultEnd + 2 * 3600) life = Pet.AdultEnd + 2 * 3600;
            if (p.Health <= 0) Die(p, p.Hunger <= 0 ? "kelaparan" : p.Thirst <= 0 ? "kehausan" : p.Sick ? "sakit parah" : "kurang perhatian");
            else if (p.AgeSec >= life) Die(p, "usia tua, hidup bahagia");
        }

        static void CountMistakes(Pet p)
        {
            int mask = (p.Hunger < 10 ? 1 : 0) | (p.Thirst < 10 ? 2 : 0) | (p.Hygiene < 10 ? 4 : 0) | (p.Happy < 10 ? 8 : 0);
            int fresh = mask & ~alarmMask;
            for (int b = 0; b < 4; b++) if ((fresh & (1 << b)) != 0) p.CareMistakes++;
            alarmMask = mask;
        }

        static void StageChanged(Pet p, Stage from, Stage to)
        {
            if (from == Stage.Egg)
            {
                p.Hunger = 60; p.Thirst = 60; p.Happy = 80; p.Energy = 80; p.Weight = 3;
                Notice("Telur menetas! Selamat datang, " + p.Name + "!");
                Sound.Win();
            }
            else
            {
                Notice(p.Name + " tumbuh menjadi " + SpeciesInfo.StageName(to) + "!");
                p.Coins += 5;
                Sound.Score();
            }
        }

        static void Die(Pet p, string cause)
        {
            p.Dead = true;
            p.Asleep = false;
            p.DeathCause = cause;
            Notice(p.Name + " telah pergi... (" + cause + ")");
            Save();
        }

        static void ClampAll(Pet p)
        {
            p.Hunger = Mathx.Clamp(p.Hunger, 0, 100);
            p.Thirst = Mathx.Clamp(p.Thirst, 0, 100);
            p.Energy = Mathx.Clamp(p.Energy, 0, 100);
            p.Hygiene = Mathx.Clamp(p.Hygiene, 0, 100);
            p.Happy = Mathx.Clamp(p.Happy, 0, 100);
            p.Health = Mathx.Clamp(p.Health, 0, 100);
            p.Weight = Mathx.Clamp(p.Weight, 1, 99);
            if (p.Coins < 0) p.Coins = 0;
        }

        static void Notice(string s)
        {
            if (Notices.Count > 6) Notices.Dequeue();
            Notices.Enqueue(s);
        }

        public static string DurText(double sec)
        {
            long s = (long)sec;
            if (s < 60) return s + " detik";
            if (s < 3600) return (s / 60) + " menit";
            return (s / 3600) + " jam " + (s % 3600 / 60) + " menit";
        }

        // ------------------------------------------------------------------ status turunan

        /// <summary>Kebutuhan paling mendesak (untuk badge & gelembung pikiran), null bila semua baik.</summary>
        public static string Urgent(Pet p)
        {
            if (p == null || p.Dead || p.Stage == Stage.Egg) return null;
            if (p.Sick) return "Sakit";
            if (p.Poop >= 2) return "Kotor";
            if (p.Hunger < 25) return "Lapar";
            if (p.Thirst < 25) return "Haus";
            if (p.Energy < 15 && !p.Asleep) return "Ngantuk";
            if (p.Hygiene < 25) return "Bau";
            if (p.Happy < 25) return "Bosan";
            return null;
        }

        public static Mood MoodOf(Pet p)
        {
            if (p.Dead) return Mood.Dead;
            if (p.Asleep) return Mood.Sleep;
            if (p.Sick) return Mood.Sick;
            double min = Math.Min(Math.Min(p.Hunger, p.Thirst), Math.Min(p.Hygiene, p.Happy));
            if (min < 25 || p.Energy < 15) return Mood.Sad;
            if (p.Happy > 70 && min > 50) return Mood.Happy;
            return Mood.Normal;
        }

        // ------------------------------------------------------------------ aksi (dari UI)
        // Mengembalikan pesan untuk ditampilkan; ok=false bila pet menolak.

        static bool Busy(Pet p, out string msg)
        {
            msg = null;
            if (p == null || p.Dead) { msg = "Tidak ada pet"; return true; }
            if (p.Stage == Stage.Egg) { msg = "Masih telur. Tunggu menetas!"; return true; }
            if (p.Asleep) { msg = "Sstt... " + p.Name + " sedang tidur"; return true; }
            return false;
        }

        public static bool Feed(out string msg)
        {
            var p = Current;
            if (Busy(p, out msg)) return false;
            if (p.Hunger > 92) { p.Happy -= 2; msg = p.Name + " sudah kenyang!"; return false; }
            p.Hunger += 30; p.Weight += 0.6; p.TimesFed++;
            if (p.Sick) p.Health += 2;
            ClampAll(p);
            msg = "Nyam! " + p.Info.Food + " enak sekali";
            return true;
        }

        public static bool Snack(out string msg)
        {
            var p = Current;
            if (Busy(p, out msg)) return false;
            if (p.Coins < 1) { msg = "Koin habis! Main / jalan-jalan untuk dapat koin"; return false; }
            if (p.Hunger > 97) { msg = p.Name + " kekenyangan"; return false; }
            p.Coins--; p.Hunger += 10; p.Happy += 15; p.Weight += 1.5; p.TimesFed++;
            ClampAll(p);
            msg = p.Info.Snack + "! Favorit! (-1 koin)";
            return true;
        }

        public static bool Drink(out string msg)
        {
            var p = Current;
            if (Busy(p, out msg)) return false;
            if (p.Thirst > 94) { msg = p.Name + " tidak haus"; return false; }
            p.Thirst += 35;
            ClampAll(p);
            msg = "Glek glek... " + p.Info.Drink + " segar!";
            return true;
        }

        /// <summary>Satu "gosokan" saat mandi.</summary>
        public static void Scrub(double amount)
        {
            var p = Current;
            if (p == null || p.Dead) return;
            p.Hygiene += amount;
            ClampAll(p);
        }

        public static bool CanBath(out string msg) => !Busy(Current, out msg);

        public static void FinishBath()
        {
            var p = Current;
            if (p == null) return;
            p.Happy += p.Personality == 3 ? 12 : 5;
            if (p.Hygiene > 95 && p.Sick && Mathx.Rand(3) == 0) p.Sick = false;
            ClampAll(p);
            Save();
        }

        public static void CleanPoop()
        {
            var p = Current;
            if (p == null || p.Poop <= 0) return;
            p.Poop--;
            p.Hygiene += 6;
            p.Happy += 2;
            ClampAll(p);
        }

        public static bool ToggleSleep(out string msg)
        {
            var p = Current;
            msg = null;
            if (p == null || p.Dead) return false;
            if (p.Stage == Stage.Egg) { msg = "Telur tidak perlu tidur"; return false; }
            if (p.Asleep)
            {
                p.Asleep = false;
                if (p.Energy < 50) { p.Happy -= 8; msg = p.Name + " bangun dengan cemberut"; }
                else msg = "Selamat pagi, " + p.Name + "!";
            }
            else
            {
                if (p.Energy > 92) { msg = p.Name + " belum ngantuk"; return false; }
                p.Asleep = true;
                msg = "Selamat tidur, " + p.Name + "... Zzz";
            }
            ClampAll(p);
            Save();
            return true;
        }

        public static bool Medicine(out string msg)
        {
            var p = Current;
            if (p == null || p.Dead || p.Stage == Stage.Egg) { msg = "Tidak perlu obat"; return false; }
            if (!p.Sick) { p.Happy -= 3; ClampAll(p); msg = p.Name + " tidak sakit, obatnya pahit!"; return false; }
            p.Sick = false; p.Health += 25; p.Happy -= 5;
            if (p.Asleep) p.Asleep = false;
            ClampAll(p);
            Save();
            msg = p.Name + " sembuh! Cepat pulih ya";
            return true;
        }

        /// <summary>Elus pet (dipanggil berkala selama diusap).</summary>
        public static void Stroke()
        {
            var p = Current;
            if (p == null || p.Dead || p.Asleep || p.Stage == Stage.Egg) return;
            p.Happy += p.Personality == 5 ? 3 : 2;
            ClampAll(p);
        }

        public static bool CanPlay(out string msg)
        {
            var p = Current;
            if (Busy(p, out msg)) return false;
            if (p.Sick) { msg = p.Name + " sakit, tidak bisa main"; return false; }
            if (p.Energy < 15) { msg = p.Name + " terlalu lelah"; return false; }
            return true;
        }

        public static void PlayResult(int score)
        {
            var p = Current;
            if (p == null || p.Dead) return;
            p.Happy += Math.Min(45, 10 + score * 2);
            p.Energy -= 15; p.Hunger -= 6; p.Thirst -= 8; p.Weight -= 1;
            p.Coins += score / 3;
            p.TimesPlayed++;
            ClampAll(p);
            Save();
        }

        public static void WalkResult(int coinsFound, int funEvents)
        {
            var p = Current;
            if (p == null || p.Dead) return;
            double fun = 20 + funEvents * 5;
            if (p.Personality == 4) fun *= 1.5;
            p.Happy += fun;
            p.Energy -= 18; p.Hygiene -= 15; p.Thirst -= 12; p.Hunger -= 6; p.Weight -= 1.5;
            p.Coins += coinsFound;
            p.Walks++;
            ClampAll(p);
            Save();
        }

        /// <summary>Ketuk telur: menghangatkan sehingga lebih cepat menetas.</summary>
        public static void WarmEgg()
        {
            var p = Current;
            if (p != null && !p.Dead && p.Stage == Stage.Egg) Simulate(p, 2.5);
        }

        public static void Hatch()
        {
            var p = Current;
            if (p != null && p.Stage == Stage.Egg) Simulate(p, Pet.EggEnd - p.AgeSec + 0.5);
        }

        // ------------------------------------------------------------------ lahir / lahir kembali

        public static void Adopt(Species s, string name)
        {
            int coins = Current != null ? Math.Max(5, Current.Coins) : 5;
            Current = Pet.NewEgg(s, name, 1, coins);
            alarmMask = 0;
            Save();
        }

        /// <summary>Pet yang mati lahir kembali sebagai telur generasi berikutnya (spesies bisa diganti).</summary>
        public static void Reborn(Species s, string name)
        {
            var old = Current;
            int gen = 1, coins = 5;
            if (old != null)
            {
                Ancestors.Insert(0, new Ancestor { Name = old.Name, Species = old.Species, AgeSec = old.AgeSec, Generation = old.Generation, Cause = old.DeathCause });
                while (Ancestors.Count > MaxAncestors) Ancestors.RemoveAt(Ancestors.Count - 1);
                gen = old.Generation + 1;
                coins = Math.Max(5, old.Coins);
            }
            Current = Pet.NewEgg(s, name, gen, coins);
            alarmMask = 0;
            Save();
        }

        // ------------------------------------------------------------------ simpan

        public static void Save()
        {
            if (Current == null) return;
            try
            {
                Current.SavedUtcTicks = TimeService.Synced ? DateTime.UtcNow.Ticks : 0;
                var sb = new StringBuilder(Current.Serialize());
                sb.Append("scale=").Append(TimeScale).Append('\n');
                for (int i = 0; i < Ancestors.Count; i++)
                {
                    var a = (Ancestor)Ancestors[i];
                    sb.Append("anc=").Append(a.Name).Append('|').Append((int)a.Species).Append('|')
                      .Append(a.AgeSec.ToString("F0")).Append('|').Append(a.Generation).Append('|').Append(a.Cause).Append('\n');
                }
                PetStorage.Save(sb.ToString());
            }
            catch { }
        }

        static void ParseExtras(string text)
        {
            Ancestors.Clear();
            var lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i].Trim();
                if (l.IndexOf("scale=") == 0)
                {
                    int v;
                    if (int.TryParse(l.Substring(6), out v))
                        for (int k = 0; k < Scales.Length; k++) if (Scales[k] == v) TimeScale = v;
                }
                else if (l.IndexOf("anc=") == 0)
                {
                    var f = l.Substring(4).Split('|');
                    if (f.Length < 5) continue;
                    int sp, gen; double age;
                    int.TryParse(f[1], out sp); double.TryParse(f[2], out age); int.TryParse(f[3], out gen);
                    Ancestors.Add(new Ancestor { Name = f[0], Species = (Species)Mathx.Clamp(sp, 0, SpeciesInfo.All.Length - 1), AgeSec = age, Generation = gen, Cause = f[4] });
                }
            }
        }

        public static void CycleTimeScale()
        {
            int i = 0;
            for (int k = 0; k < Scales.Length; k++) if (Scales[k] == TimeScale) i = k;
            TimeScale = Scales[(i + 1) % Scales.Length];
            Save();
        }
    }

    internal enum Mood { Normal, Happy, Sad, Sick, Sleep, Dead }
}
