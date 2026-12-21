using System;

namespace DalnyRubezh
{
    public enum ParamStatus { Agreed, Preliminary, Open }

    public struct ParamInfo
    {
        public ParamStatus Status; public string Name; public string Value; public string Note;
        public ParamInfo(ParamStatus s, string n, string v, string note) { Status = s; Name = n; Value = v; Note = note; }
    }

    /// <summary>
    /// Все числа в одном месте.
    /// [СОГЛАСОВАНО] - прямо задано в спецификации. [ПРЕДВАРИТЕЛЬНО] - предложение из PDF, требует плейтеста.
    /// [ОТКРЫТО] - в PDF значения нет; временная заглушка прототипа, придумана при сборке и НЕ является правилом.
    /// </summary>
    public static class GameConfig
    {
        // ===== [СОГЛАСОВАНО] =====
        public const int MinPopulation = 10, MaxPopulation = 12, MaxChildren = 2;
        public const int SettlementPopLimit = 70;
        public const float MaxChildShare = 0.5f;
        public const int WorkAge = 12, LightWorkAge = 6;
        public const int DefeatDeaths = 6;
        public const float FoodPerDay = 2f, WaterPerDay = 2f, ReserveExtraFood = 10f;
        public const float StartBerries = 20f, StartBranches = 10f, StartStones = 10f;
        public const int DaysPerMonth = 30;
        public const float GuaranteeRadiusKm = 1f;
        public const int ShelterCapacity = 4;
        public const int ShelterLogs = 4, ShelterBoughs = 6, ShelterGrass = 4;   // "актуальное предварительное предложение"
        public const int MaxZoneCells = 64;
        public const float BushManHours = 1f;
        public const float NoticeSeconds = 20f;
        public const int PregnancyMonths = 9;
        public const float NightFuelBranches = 8f;      // 8 веток на ночь
        public const float BranchesPer5Hours = 5f;      // 5 веток = 5 часов
        public const int MaxExploredTrials = 3;         // три отдельных контакта

        // ===== [ПРЕДВАРИТЕЛЬНО] (значения из PDF) =====
        public const float WalkMetersPerSecondAt1x = 3f; // ground distance per wall-clock second
        public const float MultForestHills = 1.25f, MultRough = 1.5f, MultSteep = 2f;
        public const float BerriesPerAdultDay = 6f, WorkDayHours = 8f;
        public const float SpoilRatePerDay = 0.10f, HeatShelfMult = 0.5f;
        public const float RainGatherMult = 0.9f, StormGatherMult = 0.7f;
        public const float MinutesPerRealSecond = 1f;   // 1 реальная секунда = 1 игровая минута
        public const float ForecastLoss = 0.12f;
        public const float ProvisionPerDay = 2f, ProvisionReserve = 2f;
        public const float RestHoursAfterShift = 8f;
        public const float PregBase16 = 0.08f, PregBase20 = 0.15f, PregBase35 = 0.08f;
        public const int StressMild = 3, StressHeavy = 6, StressCritical = 9;
        public const float ShelterLaborHours = 14f;     // таблица жилья по биомам из v3 (уровень 1): 12-18 ч; взято среднее
        public const float CarryDeerPortions = 24f;     // "один житель переносит тушу оленя"

        // ===== [ОТКРЫТО] - заглушки прототипа, придуманы при сборке =====
        public const float CellMeters = 5f;                         // размер клетки не задан
        public const float GatherSkillSpread = 0.2f;                // влияние навыка на скорость +-20%
        public const float ChildSpeed = 0.6f, ChildCarry = 0.5f;
        public const float ChildNearRadius6to8 = 40f, ChildNearRadius9to11 = 100f; // клетки
        public const float BushRegrowDays = 4f;
        public const float RootPortions = 1f;
        public const float LogManHours = 2f;
        public const float DistantCells = 100f;                     // "дальняя" задача
        public const float CampfireLaborHours = 1f;
        public const float FireExperimentHours = 1f;
        public const float FireExperimentTinder = 1f;
        public const float BuildMaxWorkers = 4f;
        public const int HuntMaxHunters = 8;
        public const float HuntWaitMinutes = 60f;
        public const float VisionWalk = 12f, VisionScout = 20f, StartVision = 28f;   // клетки
        public const float ScoutSurveyMinutes = 30f;
        public const int HungerDeathMeals = 6, ThirstDeathHalfDays = 6;
        public const float StressColdPerDay = 2f, StressHotPerDay = 1f, StressThirstPerDay = 1f;
        public const int StressCriticalDeathDays = 3;
        public const int TrialDayMin = 20, TrialDayMax = 22, TrialRetryDays = 3;
        public const int SettledDaysNeeded = 30;
        public const float TaskStepSlack = 0f;
        public const float WeightSkill = 1f, WeightInclination = 1f, WeightDistance = 1.2f, WeightPriority = 0.5f, WeightNoise = 0.15f;
        public const float MorningMealHour = 6f, EveningMealHour = 18f;
        public const bool SpoilageEnabledDefault = true;
        public const bool DefeatOnlyPreventable = true;             // v3: предотвратимые; foundation: все погибшие
        public const bool DefeatOnlyInSettlingPeriod = true;

        public static float CellsPerMinute { get { return WalkMetersPerSecondAt1x / (MinutesPerRealSecond * CellMeters); } }

        public static float TerrainMult(TerrainType t)
        {
            switch (t)
            {
                case TerrainType.ForestHills: return MultForestHills;
                case TerrainType.Rough: return MultRough;
                case TerrainType.Steep: return MultSteep;
                default: return 1f;
            }
        }

        public static int ShelfLifeDays(FoodType f, TempClass c)
        {
            bool plant = f == FoodType.Plant;
            switch (c)
            {
                case TempClass.Hot: return plant ? 2 : 1;
                case TempClass.Cold: return plant ? 8 : 5;
                default: return plant ? 4 : 2;
            }
        }

        public static float WeightOf(Item i)
        {
            switch (i)
            {
                case Item.Logs: return 5f;
                case Item.Stones: return 1.2f;
                case Item.Branches: return 0.6f;
                case Item.Boughs: return 0.6f;
                case Item.DryGrass: return 0.3f;
                default: return 0.5f;
            }
        }
        public const float FoodWeight = 0.4f, CarryCapacity = 10f;

        /// <summary>Реестр для экрана "Настройки - параметры" и README.</summary>
        public static readonly ParamInfo[] Registry =
        {
            new ParamInfo(ParamStatus.Agreed, "Старт", "10-12 жителей, до 2 детей; 20 ягод, 10 веток, 10 камней", "PDF §3, §9"),
            new ParamInfo(ParamStatus.Agreed, "Рацион", "2 порции пищи и 2 ед. воды на жителя в день", "первая порция утром"),
            new ParamInfo(ParamStatus.Preliminary, "Укрытие", "4 места, материалы зависят от региона и запасов у старта", "Подробности в меню «Лагерь»"),
            new ParamInfo(ParamStatus.Agreed, "Зона сбора", "свободная форма, не более 64x64 клетки", ""),
            new ParamInfo(ParamStatus.Agreed, "Куст ягод / кучка камней", "1 человеко-час", "путь и доставка отдельно"),
            new ParamInfo(ParamStatus.Preliminary, "Скорость пути", "3 м/с при ×1 на равнине, 2,4 в лесистых холмах, 2 на пересечённой земле и 1,5 на склоне", "§8"),
            new ParamInfo(ParamStatus.Preliminary, "Время", "1 реальная секунда = 1 игровая минута; пауза, x1, x2, x4, x8", "§3 спецификации"),
            new ParamInfo(ParamStatus.Preliminary, "Сбор ягод", "6 порций на взрослого за 8 ч => 0,75 порции за куст", "вывод из двух PDF-значений"),
            new ParamInfo(ParamStatus.Preliminary, "Порча пищи", "срок по таблице, затем 10% остатка в день", "в spec предложено не моделировать - переключатель в настройках"),
            new ParamInfo(ParamStatus.Preliminary, "Рождения", "8% / 15% / 8% раз в год; беременность 9 мес.", "§3"),
            new ParamInfo(ParamStatus.Preliminary, "Охота", "таблицы успех/травма/гибель, выход 2/24/48/120", "§10"),
            new ParamInfo(ParamStatus.Open, "Размер клетки", "5 м", "в PDF не задан"),
            new ParamInfo(ParamStatus.Open, "Выбор работы", "очки: навык + склонность - расстояние + приоритет + шум", "формулы и веса в PDF не заданы"),
            new ParamInfo(ParamStatus.Open, "Опыты с огнём", "3 опыта минимум в 2 разных дня; опыт = 1 ч и 1 порция растопки", "модель освоения из §5, расход придуман"),
            new ParamInfo(ParamStatus.Open, "Трудоёмкость", "укрытие 14 ч, костёр 1 ч, бревно 2 ч", "укрытие - из таблицы жилья v3 (12-18 ч), остальное придумано"),
            new ParamInfo(ParamStatus.Open, "Переносимый вес", "10 условных единиц; бревно 5, камень 1,2, ветка 0,6", "в PDF не задан"),
            new ParamInfo(ParamStatus.Open, "Смерть от голода / жажды", "6 пропущенных приёмов пищи / 6 полусуток без воды", "в PDF не задано"),
            new ParamInfo(ParamStatus.Open, "Стресс", "+2/день холод или жара, +1 без воды; -1 за укрытие, -1 за костёр ночью", "пороги 3/6/9 из §15, скорость придумана"),
            new ParamInfo(ParamStatus.Open, "Испытание", "день 20-22; проверка готовности; провал - повтор через 3 дня без потерь", "расписание и последствия в PDF не заданы"),
            new ParamInfo(ParamStatus.Open, "Конец периода становления", "30 дней подряд: жильё + огонь + пища + вода", "в v3 помечено как предложение"),
            new ParamInfo(ParamStatus.Open, "Поражение", "6 предотвратимых смертей в период становления", "foundation: 6 любых за этап - противоречие, см. README"),
        };
    }
}
