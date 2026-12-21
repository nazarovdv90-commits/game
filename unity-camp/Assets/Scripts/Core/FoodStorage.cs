using System.Collections.Generic;

namespace DalnyRubezh
{
    public class FoodBatch
    {
        public FoodType Type;
        public float Amount;
        public int CollectedDay;
        public float Wear; // доля израсходованного срока хранения (1.0 = срок вышел)
    }

    /// <summary>Партии пищи по времени сбора. Срок хранения без потерь, затем 10% остатка в день.</summary>
    public class FoodStorage
    {
        public readonly List<FoodBatch> Batches = new List<FoodBatch>();

        public float Total { get { float t = 0; foreach (var b in Batches) t += b.Amount; return t; } }

        public float TotalOf(FoodType type)
        {
            float t = 0; foreach (var b in Batches) if (b.Type == type) t += b.Amount; return t;
        }

        public void Add(FoodType type, float amount, int day)
        {
            if (amount <= 0f) return;
            foreach (var b in Batches)
                if (b.Type == type && b.CollectedDay == day) { b.Amount += amount; return; }
            Batches.Add(new FoodBatch { Type = type, Amount = amount, CollectedDay = day });
        }

        /// <summary>Списывает пищу, сначала самые старые партии.</summary>
        public float Consume(float amount)
        {
            float left = amount;
            for (int i = 0; i < Batches.Count && left > 0f; i++)
            {
                var b = Batches[i];
                float take = left < b.Amount ? left : b.Amount;
                b.Amount -= take; left -= take;
            }
            Batches.RemoveAll(x => x.Amount < 0.001f);
            return amount - left;
        }

        /// <summary>Конец дня: старение партий и порча. Возвращает испорченный объём.</summary>
        public float EndOfDay(TempClass temp, bool heatwave, float shelfMult)
        {
            float spoiled = 0f;
            foreach (var b in Batches)
            {
                float life = GameConfig.ShelfLifeDays(b.Type, temp) * shelfMult;
                if (heatwave) life *= GameConfig.HeatShelfMult;
                if (life < 0.25f) life = 0.25f;
                b.Wear += 1f / life;
                if (b.Wear > 1.0001f)
                {
                    float loss = b.Amount * GameConfig.SpoilRatePerDay;
                    b.Amount -= loss; spoiled += loss;
                }
            }
            Batches.RemoveAll(x => x.Amount < 0.01f);
            return spoiled;
        }
    }
}
