using System.Drawing;

namespace Weather.Monitor.Pets
{
    internal enum Species { Robot, Dragon, Kitsune, Mochi, Alien, Hero, Prisma, Bit, Nebula, Dino }

    internal enum Stage { Egg, Baby, Child, Teen, Adult, Elder }

    /// <summary>Data statis tiap spesies: nama, jenis, gaya visual, makanan, warna habitat.</summary>
    internal class SpeciesInfo
    {
        public Species Id;
        public string Kind;      // jenis makhluk
        public string Style;     // gaya visual (3D / 2D / Pixel / Partikel)
        public string Desc;
        public string Food, Snack, Drink;
        public Color Main, Accent;
        public Color RoomTop, RoomBottom, Floor;
        public string[] Names;

        public static readonly SpeciesInfo[] All =
        {
            new SpeciesInfo
            {
                Id = Species.Robot, Kind = "Robot", Style = "3D Metalik",
                Desc = "Robot mungil berlayar wajah. Suka baterai & oli.",
                Food = "Baterai", Snack = "Mur & Baut", Drink = "Oli Segar",
                Main = Color.FromArgb(150, 170, 200), Accent = Color.FromArgb(0, 220, 255),
                RoomTop = Color.FromArgb(30, 40, 60), RoomBottom = Color.FromArgb(50, 64, 90), Floor = Color.FromArgb(70, 80, 100),
                Names = new[] { "Bolt", "Sprocket", "Volta", "Nano" }
            },
            new SpeciesInfo
            {
                Id = Species.Dragon, Kind = "Naga (Mistik)", Style = "2D Vektor",
                Desc = "Naga kecil bersayap. Kalau senang menyemburkan api!",
                Food = "Daging Panggang", Snack = "Batu Bara", Drink = "Air Mineral",
                Main = Color.FromArgb(70, 190, 100), Accent = Color.FromArgb(255, 200, 60),
                RoomTop = Color.FromArgb(60, 30, 30), RoomBottom = Color.FromArgb(100, 50, 40), Floor = Color.FromArgb(90, 70, 60),
                Names = new[] { "Drakko", "Ember", "Pyro", "Sisik" }
            },
            new SpeciesInfo
            {
                Id = Species.Kitsune, Kind = "Rubah Roh (Mistik)", Style = "2D Bercahaya",
                Desc = "Rubah roh. Ekornya bertambah seiring usia, sampai 9!",
                Food = "Tahu Goreng", Snack = "Mochi", Drink = "Teh Hijau",
                Main = Color.FromArgb(255, 150, 60), Accent = Color.FromArgb(120, 220, 255),
                RoomTop = Color.FromArgb(40, 30, 60), RoomBottom = Color.FromArgb(70, 50, 80), Floor = Color.FromArgb(120, 90, 60),
                Names = new[] { "Lumi", "Kiko", "Yuki", "Hana" }
            },
            new SpeciesInfo
            {
                Id = Species.Mochi, Kind = "Bola Bulu", Style = "2D Berbulu",
                Desc = "Bola bulu super empuk & kenyal. Sangat manja.",
                Food = "Wortel", Snack = "Biji Bunga", Drink = "Susu",
                Main = Color.FromArgb(255, 180, 200), Accent = Color.FromArgb(255, 240, 245),
                RoomTop = Color.FromArgb(255, 220, 230), RoomBottom = Color.FromArgb(240, 190, 210), Floor = Color.FromArgb(200, 150, 120),
                Names = new[] { "Mochi", "Pompom", "Kapas", "Bubu" }
            },
            new SpeciesInfo
            {
                Id = Species.Alien, Kind = "Alien", Style = "3D Jelly",
                Desc = "Alien bermata satu dari galaksi jauh. Melayang & bertentakel.",
                Food = "Pizza Meteor", Snack = "Debu Bintang", Drink = "Soda Plasma",
                Main = Color.FromArgb(120, 230, 90), Accent = Color.FromArgb(200, 120, 255),
                RoomTop = Color.FromArgb(10, 10, 40), RoomBottom = Color.FromArgb(30, 20, 70), Floor = Color.FromArgb(60, 60, 90),
                Names = new[] { "Zib", "Blorp", "Quu", "Xilo" }
            },
            new SpeciesInfo
            {
                Id = Species.Hero, Kind = "Super Hero", Style = "2D Jubah",
                Desc = "Pahlawan cilik berjubah. Dewasa nanti bisa terbang!",
                Food = "Nasi Goreng Super", Snack = "Pisang Energi", Drink = "Jus Kekuatan",
                Main = Color.FromArgb(40, 110, 230), Accent = Color.FromArgb(230, 40, 50),
                RoomTop = Color.FromArgb(80, 140, 220), RoomBottom = Color.FromArgb(150, 190, 240), Floor = Color.FromArgb(110, 110, 130),
                Names = new[] { "Kapten Kilat", "Garuda Cilik", "Bintang Biru", "Petir Muda" }
            },
            new SpeciesInfo
            {
                Id = Species.Prisma, Kind = "Golem Kristal", Style = "3D Low-Poly",
                Desc = "Kristal hidup yang berputar. Warnanya berubah sesuai suasana hati.",
                Food = "Mineral", Snack = "Kristal Gula", Drink = "Embun Pagi",
                Main = Color.FromArgb(80, 200, 255), Accent = Color.FromArgb(255, 120, 230),
                RoomTop = Color.FromArgb(20, 30, 50), RoomBottom = Color.FromArgb(40, 60, 90), Floor = Color.FromArgb(70, 70, 100),
                Names = new[] { "Prisma", "Kuarsa", "Safir", "Opal" }
            },
            new SpeciesInfo
            {
                Id = Species.Bit, Kind = "Makhluk Retro", Style = "Pixel 8-bit",
                Desc = "Makhluk dari dunia game jadul. Semua serba kotak-kotak!",
                Food = "Kue 8-bit", Snack = "Koin Cokelat", Drink = "Soda Pixel",
                Main = Color.FromArgb(255, 210, 60), Accent = Color.FromArgb(230, 60, 60),
                RoomTop = Color.FromArgb(60, 120, 220), RoomBottom = Color.FromArgb(100, 160, 240), Floor = Color.FromArgb(180, 100, 50),
                Names = new[] { "Bit", "Byte", "Chip", "Piksel" }
            },
            new SpeciesInfo
            {
                Id = Species.Nebula, Kind = "Roh Kosmik", Style = "Partikel",
                Desc = "Tubuhnya dari debu bintang yang berputar. Bersinar di gelap.",
                Food = "Cahaya Bintang", Snack = "Komet Mini", Drink = "Embun Galaksi",
                Main = Color.FromArgb(180, 120, 255), Accent = Color.FromArgb(120, 255, 240),
                RoomTop = Color.FromArgb(5, 5, 20), RoomBottom = Color.FromArgb(20, 10, 40), Floor = Color.FromArgb(40, 30, 60),
                Names = new[] { "Nebula", "Orion", "Vega", "Kosmo" }
            },
            new SpeciesInfo
            {
                Id = Species.Dino, Kind = "Dino Imut", Style = "2D Kartun",
                Desc = "Bayi dinosaurus dengan duri warna-warni. Suka daun pakis.",
                Food = "Daun Pakis", Snack = "Buah Beri", Drink = "Air Sungai",
                Main = Color.FromArgb(90, 200, 200), Accent = Color.FromArgb(255, 130, 80),
                RoomTop = Color.FromArgb(120, 200, 140), RoomBottom = Color.FromArgb(170, 220, 150), Floor = Color.FromArgb(130, 100, 60),
                Names = new[] { "Tiko", "Rexa", "Dodo", "Krispi" }
            },
        };

        public static SpeciesInfo Of(Species s) => All[(int)s];

        public static string StageName(Stage s)
        {
            switch (s)
            {
                case Stage.Egg: return "Telur";
                case Stage.Baby: return "Bayi";
                case Stage.Child: return "Anak";
                case Stage.Teen: return "Remaja";
                case Stage.Adult: return "Dewasa";
                default: return "Tua";
            }
        }
    }

    internal static class Personality
    {
        public static readonly string[] Names = { "Ceria", "Rakus", "Pemalas", "Rapi", "Petualang", "Manja" };
        public static readonly string[] Desc =
        {
            "Jarang murung",
            "Cepat lapar",
            "Cepat lelah",
            "Tidak cepat kotor",
            "Paling senang jalan-jalan",
            "Butuh banyak perhatian"
        };
    }
}
