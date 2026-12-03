using System;
using System.Text;

namespace Weather.Monitor.Pets
{
    /// <summary>
    /// Status satu pet. Semua kebutuhan bernilai 0..100 (100 = terpenuhi).
    /// Umur dihitung dalam "detik pet" (detik nyata x skala waktu).
    /// </summary>
    internal class Pet
    {
        // durasi tiap tahap (detik pet) pada skala 1x
        public const double EggEnd = 60;                 // 1 menit
        public const double BabyEnd = 30 * 60;           // 30 menit
        public const double ChildEnd = 3 * 3600;         // 3 jam
        public const double TeenEnd = 8 * 3600;          // 8 jam
        public const double AdultEnd = 32 * 3600;        // 32 jam

        public Species Species;
        public string Name = "";
        public int Generation = 1;
        public int Personality;
        public double AgeSec;
        public double Lifespan = 44 * 3600;               // mati alami (diacak saat lahir)

        public double Hunger = 80, Thirst = 80, Energy = 90, Hygiene = 100, Happy = 80, Health = 100;
        public double Weight = 5;
        public int Poop;
        public bool Sick;
        public bool Asleep;
        public bool Dead;
        public string DeathCause = "";
        public int Coins = 5;
        public int CareMistakes;
        public int TimesFed, TimesPlayed, Walks;
        public double PoopTimer;                          // detik pet sampai kotoran berikutnya
        public long SavedUtcTicks;                        // 0 = jam belum sinkron saat disimpan

        public SpeciesInfo Info => SpeciesInfo.Of(Species);

        public Stage Stage
        {
            get
            {
                if (AgeSec < EggEnd) return Stage.Egg;
                if (AgeSec < BabyEnd) return Stage.Baby;
                if (AgeSec < ChildEnd) return Stage.Child;
                if (AgeSec < TeenEnd) return Stage.Teen;
                if (AgeSec < AdultEnd) return Stage.Adult;
                return Stage.Elder;
            }
        }

        public static Pet NewEgg(Species s, string name, int generation, int coins)
        {
            var r = Core.Mathx.Rnd;
            return new Pet
            {
                Species = s,
                Name = name,
                Generation = generation,
                Personality = r.Next(Pets.Personality.Names.Length),
                Lifespan = (40 + r.Next(9)) * 3600,
                Coins = coins,
                PoopTimer = 1800
            };
        }

        public string AgeText()
        {
            long s = (long)AgeSec;
            if (s < 60) return s + " dtk";
            if (s < 3600) return (s / 60) + " mnt";
            long h = s / 3600, m = (s % 3600) / 60;
            if (h < 24) return h + "j " + m + "m";
            return (h / 24) + "h " + (h % 24) + "j";
        }

        // ---------- serialisasi sederhana key=value ----------

        public string Serialize()
        {
            var sb = new StringBuilder();
            Put(sb, "v", "1");
            Put(sb, "species", ((int)Species).ToString());
            Put(sb, "name", Clean(Name));
            Put(sb, "gen", Generation.ToString());
            Put(sb, "pers", Personality.ToString());
            Put(sb, "age", AgeSec.ToString("F1"));
            Put(sb, "life", Lifespan.ToString("F0"));
            Put(sb, "hunger", Hunger.ToString("F2"));
            Put(sb, "thirst", Thirst.ToString("F2"));
            Put(sb, "energy", Energy.ToString("F2"));
            Put(sb, "hygiene", Hygiene.ToString("F2"));
            Put(sb, "happy", Happy.ToString("F2"));
            Put(sb, "health", Health.ToString("F2"));
            Put(sb, "weight", Weight.ToString("F2"));
            Put(sb, "poop", Poop.ToString());
            Put(sb, "sick", Sick ? "1" : "0");
            Put(sb, "asleep", Asleep ? "1" : "0");
            Put(sb, "dead", Dead ? "1" : "0");
            Put(sb, "cause", DeathCause);
            Put(sb, "coins", Coins.ToString());
            Put(sb, "mistakes", CareMistakes.ToString());
            Put(sb, "fed", TimesFed.ToString());
            Put(sb, "played", TimesPlayed.ToString());
            Put(sb, "walks", Walks.ToString());
            Put(sb, "pooptimer", PoopTimer.ToString("F0"));
            Put(sb, "utc", SavedUtcTicks.ToString());
            return sb.ToString();
        }

        static string Clean(string s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                sb.Append(c < ' ' || c == '|' || c == '=' ? ' ' : c);
            }
            return sb.ToString();
        }

        static void Put(StringBuilder sb, string k, string v)
        {
            sb.Append(k); sb.Append('='); sb.Append(v); sb.Append('\n');
        }

        public static Pet Deserialize(string text)
        {
            if (text == null) return null;
            var p = new Pet();
            bool any = false;
            var lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq), v = line.Substring(eq + 1);
                any = true;
                switch (k)
                {
                    case "species": p.Species = (Species)Core.Mathx.Clamp(I(v), 0, SpeciesInfo.All.Length - 1); break;
                    case "name": p.Name = v; break;
                    case "gen": p.Generation = I(v); break;
                    case "pers": p.Personality = Core.Mathx.Clamp(I(v), 0, Pets.Personality.Names.Length - 1); break;
                    case "age": p.AgeSec = D(v); break;
                    case "life": p.Lifespan = D(v); break;
                    case "hunger": p.Hunger = D(v); break;
                    case "thirst": p.Thirst = D(v); break;
                    case "energy": p.Energy = D(v); break;
                    case "hygiene": p.Hygiene = D(v); break;
                    case "happy": p.Happy = D(v); break;
                    case "health": p.Health = D(v); break;
                    case "weight": p.Weight = D(v); break;
                    case "poop": p.Poop = I(v); break;
                    case "sick": p.Sick = v == "1"; break;
                    case "asleep": p.Asleep = v == "1"; break;
                    case "dead": p.Dead = v == "1"; break;
                    case "cause": p.DeathCause = v; break;
                    case "coins": p.Coins = I(v); break;
                    case "mistakes": p.CareMistakes = I(v); break;
                    case "fed": p.TimesFed = I(v); break;
                    case "played": p.TimesPlayed = I(v); break;
                    case "walks": p.Walks = I(v); break;
                    case "pooptimer": p.PoopTimer = D(v); break;
                    case "utc": long t; p.SavedUtcTicks = long.TryParse(v, out t) ? t : 0; break;
                }
            }
            if (!any || p.Name.Length == 0) return null;
            if (p.Lifespan < Pet.AdultEnd) p.Lifespan = 44 * 3600;
            return p;
        }

        static int I(string s) { int v; return int.TryParse(s, out v) ? v : 0; }
        static double D(string s) { double v; return double.TryParse(s, out v) ? v : 0; }
    }
}
