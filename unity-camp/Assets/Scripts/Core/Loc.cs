namespace DalnyRubezh
{
    /// <summary>Русские названия. Названия видов и объектов - рабочие, региональная привязка не утверждена.</summary>
    public static class Loc
    {
        public static string BiomeName(Biome b)
        {
            switch (b)
            {
                case Biome.BirchForest: return "Берёзовый лес";
                case Biome.ConiferForest: return "Тайга";
                case Biome.MixedForest: return "Смешанный лес";
                case Biome.Steppe: return "Степь";
                case Biome.Desert: return "Пустыня";
                case Biome.Tundra: return "Тундра";
                case Biome.Savanna:return "Саванна";
                case Biome.ColdSteppe:return "Холодная степь";
                case Biome.Oasis:return "Оазис";
                case Biome.Alpine:return "Горная тундра";
                case Biome.WetMeadow:return "Влажные луга";
                case Biome.Jungle: return "Джунгли";
                default: return "Тропический лес";
            }
        }

        public static string SeasonName(SeasonId s)
        {
            switch (s)
            {
                case SeasonId.Spring: return "Весна";
                case SeasonId.Summer: return "Лето";
                case SeasonId.Autumn: return "Осень";
                case SeasonId.Winter: return "Зима";
                case SeasonId.Dry: return "Сухой период";
                case SeasonId.Wet: return "Влажный период";
                case SeasonId.AfterRain: return "После осадков";
                default: return "Обычный период";
            }
        }

        public static string SeasonShort(SeasonId s, Biome b)
        {
            if (s == SeasonId.Summer && b == Biome.Tundra) return "Короткое лето";
            return SeasonName(s);
        }

        public static string WeatherName(Weather w, Biome b)
        {
            switch (w)
            {
                case Weather.Rain: return "Дождь";
                case Weather.Storm: return b == Biome.Tundra ? "Метель" : "Буря";
                default: return "Ясно";
            }
        }

        public static string Item(Item i)
        {
            switch (i)
            {
                case DalnyRubezh.Item.Branches: return "ветки";
                case DalnyRubezh.Item.Stones: return "камни";
                case DalnyRubezh.Item.Logs: return "брёвна";
                case DalnyRubezh.Item.Boughs: return "лапник";
                case DalnyRubezh.Item.DryGrass: return "сухая трава";
                case DalnyRubezh.Item.Hide: return "обработанная шкура";
                case DalnyRubezh.Item.Cord: return "связка шнура";
                case DalnyRubezh.Item.Flake: return "каменная заготовка";
                default: return "панцирь";
            }
        }

        public static string Material(Item item,Biome region){
            if(item==DalnyRubezh.Item.Boughs){
                switch(region){
                    case Biome.TropicalForest:case Biome.Jungle:return "крупные листья";
                    case Biome.Desert:return "колючие ветви";
                    case Biome.Tundra:return "карликовые ветви";
                    case Biome.Steppe:case Biome.Savanna:return "охапки ветвей";
                    case Biome.BirchForest:return "ветви с листвой";
                }
            }
            if(item==DalnyRubezh.Item.Logs){
                if(region==Biome.Desert)return "сухие стволы";
                if(region==Biome.Tundra)return "плавник";
            }
            return Item(item);
        }

        public static string Obj(ObjKind k, Biome b, bool recognized)
        {
            switch (k)
            {
                case ObjKind.BerryBush: return "Куст ягод";
                case ObjKind.RootPlant: return recognized ? "Корнеплоды" : "Неизвестное растение";
                case ObjKind.StoneCache: return "Кучка камней";
                case ObjKind.BranchGroup: return "Ветки";
                case ObjKind.GrassTuft: return "Пучок сухой травы";
                case ObjKind.Cave: return "Пещера";
                case ObjKind.BoughGroup:
                    string label=Material(DalnyRubezh.Item.Boughs,b);
                    return char.ToUpper(label[0])+label.Substring(1);
                default:
                    if (b == Biome.Desert) return "Сухой ствол";
                    if (b == Biome.Tundra) return "Плавник";
                    return "Бревно";
            }
        }

        public static string Species(Species s)
        {
            switch (s)
            {
                case DalnyRubezh.Species.Hare: return "Заяц";
                case DalnyRubezh.Species.Deer: return "Олень";
                case DalnyRubezh.Species.Bison: return "Зубр";
                default: return "Мамонт";
            }
        }

        public static string Status(TaskStatus s)
        {
            switch (s)
            {
                case TaskStatus.Waiting: return "Ожидает исполнителя";
                case TaskStatus.Moving: return "Направляется к цели";
                case TaskStatus.Working: return "Выполняется";
                case TaskStatus.Paused: return "Приостановлена";
                case TaskStatus.Done: return "Завершена";
                default: return "Отменена";
            }
        }

        public static string Skill(SkillState s)
        {
            return s == SkillState.Mastered ? "освоен" : s == SkillState.Learning ? "изучается" : "не изучен";
        }

        public static string Level(float v)
        {
            return v < 0.2f ? "новичок" : v < 0.4f ? "неплохо" : v < 0.6f ? "умело" : "мастерски";
        }

        public static string Inclination(float v)
        {
            return v < 0.25f ? "не тянет" : v < 0.6f ? "спокойно относится" : "тянет";
        }

        public static readonly string[] Nicknames =
        {
            "Угорь", "Сивый", "Лис", "Мох", "Тень", "Галка", "Кремень", "Ольха", "Шишка", "Рыжик", "Синица", "Корень",
            "Прут", "Седой", "Ласка", "Хмурый", "Ёрш", "Бурый", "Пеструшка", "Скрип", "Дымок", "Заря", "Сорока", "Кочка",
            "Верес", "Топтыга", "Колос", "Хруст", "Вьюн", "Листок", "Рябина", "Тихоня", "Бусина", "Камыш", "Ракита", "Жук",
            "Репей", "Иволга", "Плёс", "Голубь", "Ёж", "Малёк", "Выдра", "Дубок", "Стриж", "Берёста", "Крапива", "Лучина"
        };
    }
}
