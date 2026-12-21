using System;
using System.Collections.Generic;

namespace DalnyRubezh
{
    public struct SeasonSpan
    {
        public SeasonId Season; public int Days;
        public SeasonSpan(SeasonId s, int d) { Season = s; Days = d; }
    }

    /// <summary>
    /// Профиль климата/биома. Длительность сезонов задаётся профилем (универсальная не утверждена) - [ПРЕДВАРИТЕЛЬНО].
    /// </summary>
    public class ClimateProfile
    {
        public Biome Biome;
        public SeasonSpan[] Cycle;
        public float TigerChance;
        public float ShelfLifeMult = 1f;
        public float[] TerrainWeights = { 0.5f, 0.3f, 0.15f, 0.05f }; // Flat, ForestHills, Rough, Steep

        static readonly Dictionary<Biome, ClimateProfile> cache=new Dictionary<Biome, ClimateProfile>();

        public static ClimateProfile Get(Biome b)
        {
            lock(cache){
            ClimateProfile p;
            if (!cache.TryGetValue(b, out p)) { p = Make(b); cache[b] = p; }
            return p;
            }
        }

        static SeasonSpan[] Four(int sp, int su, int au, int wi)
        {
            return new[]
            {
                new SeasonSpan(SeasonId.Spring, sp), new SeasonSpan(SeasonId.Summer, su),
                new SeasonSpan(SeasonId.Autumn, au), new SeasonSpan(SeasonId.Winter, wi)
            };
        }

        static ClimateProfile Make(Biome b)
        {
            var p = new ClimateProfile { Biome = b };
            switch (b)
            {
                case Biome.MixedForest:
                case Biome.BirchForest:
                    p.Cycle = Four(90, 90, 90, 90); p.TigerChance = 0.5f;
                    p.TerrainWeights = new[] { 0.35f, 0.40f, 0.20f, 0.05f }; break;
                case Biome.ConiferForest:
                    p.Cycle = Four(90, 90, 90, 90); p.TigerChance = 0.5f;
                    p.TerrainWeights = new[] { 0.30f, 0.40f, 0.22f, 0.08f }; break;
                case Biome.Steppe:
                    p.Cycle = Four(90, 90, 90, 90); p.TigerChance = 0.1f;
                    p.TerrainWeights = new[] { 0.70f, 0.15f, 0.12f, 0.03f }; break;
                case Biome.Desert:
                    p.Cycle = new[] { new SeasonSpan(SeasonId.Normal, 360) }; p.TigerChance = 0f;
                    p.TerrainWeights = new[] { 0.55f, 0.05f, 0.28f, 0.12f }; break;
                case Biome.Tundra:
                    p.Cycle = Four(60, 45, 75, 180); p.TigerChance = 0f;
                    p.TerrainWeights = new[] { 0.45f, 0.10f, 0.35f, 0.10f }; break;
                case Biome.Savanna:
                    p.Cycle = new[] { new SeasonSpan(SeasonId.Dry, 225), new SeasonSpan(SeasonId.Wet, 135) };
                    p.TerrainWeights = new[] { .64f, .20f, .12f, .04f }; break;
                case Biome.Jungle:
                    p.Cycle = new[] { new SeasonSpan(SeasonId.Dry, 150), new SeasonSpan(SeasonId.Wet, 210) };
                    p.TigerChance = 0.6f;
                    p.TerrainWeights = new[] { 0.20f, 0.45f, 0.25f, 0.10f }; break;
                default: // TropicalForest
                    p.Cycle = new[] { new SeasonSpan(SeasonId.Dry, 180), new SeasonSpan(SeasonId.Wet, 180) };
                    p.TigerChance = 0.6f; p.ShelfLifeMult = 0.75f; // сырость - ускоренная порча [ПРЕДВАРИТЕЛЬНО]
                    p.TerrainWeights = new[] { 0.25f, 0.45f, 0.22f, 0.08f }; break;
            }
            return p;
        }

        public int CycleLength { get { int t = 0; foreach (var s in Cycle) t += s.Days; return t; } }

        public SeasonId[] SeasonList()
        {
            var l = new List<SeasonId>();
            foreach (var c in Cycle) l.Add(c.Season);
            return l.ToArray();
        }

        /// <summary>Сезон по номеру дня от старта (0 - первый день) для заданного стартового сезона.</summary>
        public SeasonId SeasonAtDay(int dayIndex, SeasonId start)
        {
            int idx = 0;
            for (int i = 0; i < Cycle.Length; i++) if (Cycle[i].Season == start) idx = i;
            int t = Math.Max(0, dayIndex) % CycleLength;
            for (int k = 0; k < Cycle.Length; k++)
            {
                var span = Cycle[(idx + k) % Cycle.Length];
                if (t < span.Days) return span.Season;
                t -= span.Days;
            }
            return Cycle[idx].Season;
        }

        static float Pick(SeasonId s, float sp, float su, float au, float wi)
        {
            switch (s)
            {
                case SeasonId.Spring: return sp;
                case SeasonId.Summer: return su;
                case SeasonId.Autumn: return au;
                case SeasonId.Winter: return wi;
                default: return 1f;
            }
        }

        /// <summary>Множитель сбора дикой растительной пищи [ПРЕДВАРИТЕЛЬНО].</summary>
        public float GatherMultiplier(SeasonId s)
        {
            switch (Biome)
            {
                case Biome.MixedForest:
                case Biome.BirchForest: return Pick(s, 0.8f, 1.2f, 1.1f, 0.4f);
                case Biome.ConiferForest: return Pick(s, 0.8f, 1.0f, 0.9f, 0.5f);
                case Biome.Steppe: return Pick(s, 1.0f, 0.7f, 0.8f, 0.4f);
                case Biome.Tundra: return Pick(s, 0.3f, 1.0f, 0.4f, 0.1f);
                case Biome.Savanna: return s == SeasonId.Wet ? 1.15f : .57f;
                case Biome.Desert: return s == SeasonId.AfterRain ? 0.8f : 0.3f;
                default: return s == SeasonId.Wet ? 1.2f : 0.8f;
            }
        }

        public TempClass Temp(SeasonId s)
        {
            switch (Biome)
            {
                case Biome.MixedForest:
                case Biome.BirchForest:
                case Biome.ConiferForest: return s == SeasonId.Winter ? TempClass.Cold : TempClass.Moderate;
                case Biome.Steppe:
                    if (s == SeasonId.Winter) return TempClass.Cold;
                    return s == SeasonId.Summer ? TempClass.Hot : TempClass.Moderate;
                case Biome.Desert: return TempClass.Hot;
                case Biome.Tundra: return s == SeasonId.Summer ? TempClass.Moderate : TempClass.Cold;
                default: return s == SeasonId.Wet ? TempClass.Moderate : TempClass.Hot;
            }
        }

        /// <summary>Вероятности погоды на день [ПРЕДВАРИТЕЛЬНО].</summary>
        public void WeatherChances(SeasonId s, out float rain, out float storm, out float heat)
        {
            rain = 0.15f; storm = 0.04f; heat = 0f;
            switch (Biome)
            {
                case Biome.MixedForest:
                case Biome.BirchForest: rain = 0.20f; break;
                case Biome.ConiferForest: rain = 0.22f; break;
                case Biome.Steppe: rain = s == SeasonId.Summer ? 0.08f : 0.12f; break;
                case Biome.Desert: rain = 0.04f; storm = 0.02f; break;
                case Biome.Tundra: rain = 0.12f; storm = s == SeasonId.Winter ? 0.15f : 0.05f; break;
                case Biome.Savanna: rain = s == SeasonId.Wet ? .37f : .03f; storm = s == SeasonId.Wet ? .08f : .01f; break;
                case Biome.Jungle: rain = s == SeasonId.Wet ? 0.50f : 0.20f; storm = s == SeasonId.Wet ? 0.10f : 0.04f; break;
                default: rain = s == SeasonId.Wet ? 0.45f : 0.15f; storm = s == SeasonId.Wet ? 0.08f : 0.04f; break;
            }
            if (Temp(s) == TempClass.Hot) heat = Biome == Biome.Desert ? 0.15f : 0.10f;
        }

        /// <summary>Рассвет и закат (часы) - упрощённо по сезону [ПРЕДВАРИТЕЛЬНО].</summary>
        public void Daylight(SeasonId s, out float dawn, out float dusk)
        {
            dawn = 6.5f; dusk = 18.5f;
            switch (Biome)
            {
                case Biome.Jungle:
                case Biome.Savanna:
                case Biome.TropicalForest: dawn = 6f; dusk = 18f; return;
                case Biome.Desert: dawn = 5.5f; dusk = 19f; return;
                case Biome.Tundra:
                    if (s == SeasonId.Winter) { dawn = 10f; dusk = 14f; }
                    else if (s == SeasonId.Summer) { dawn = 3f; dusk = 22.5f; }
                    return;
            }
            if (s == SeasonId.Winter) { dawn = 8f; dusk = 16.5f; }
            else if (s == SeasonId.Summer) { dawn = 5f; dusk = 21f; }
        }

        /// <summary>Описательное рабочее название региона (без современных топонимов) [ПРЕДВАРИТЕЛЬНО].</summary>
        public string RegionName()
        {
            switch (Biome)
            {
                case Biome.Tundra: return "Стылые травяные края";
                case Biome.Savanna: return "Край высоких трав";
                case Biome.MixedForest: return "Лесное пограничье";
                case Biome.BirchForest: return "Берёзовое пограничье";
                case Biome.Steppe: return "Травяные равнины";
                case Biome.ConiferForest: return "Земли больших рек";
                case Biome.Desert: return "Край сухих долин";
                default: return "Край тёплых дождей";
            }
        }
    }
}
