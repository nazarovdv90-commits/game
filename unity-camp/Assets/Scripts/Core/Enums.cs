namespace DalnyRubezh
{
    public enum Biome { BirchForest, ConiferForest, Steppe, Desert, Tundra, Jungle, TropicalForest, Alpine, WetMeadow, Savanna, ColdSteppe, Oasis, MixedForest }
    public enum SeasonId { Spring, Summer, Autumn, Winter, Dry, Wet, Normal, AfterRain }
    public enum Weather { Clear, Rain, Storm }              // Storm = буря (в тундре - метель)
    public enum TempClass { Hot, Moderate, Cold }
    public enum TerrainType : byte { Flat, ForestHills, Rough, Steep, Water, Chasm }
    public enum FoodType { Plant, RawMeat, RawFish }
    public enum Item { Branches, Stones, Logs, Boughs, DryGrass, Hide, Cord, Flake, Shell }
    public enum ObjKind { BerryBush, RootPlant, StoneCache, BranchGroup, BoughGroup, GrassTuft, Log, Cave }
    public enum TaskKind { Gather, Scout, Build, Hunt }
    public enum TaskStatus { Waiting, Moving, Working, Paused, Done, Cancelled }
    public enum BuildingKind { Shelter, Campfire }
    public enum Species { Hare, Deer, Bison, Mammoth }
    public enum Sex { Male, Female }
    public enum SkillId { Observation, Gathering, Fire, Shelter, Tracking }
    public enum SkillState { NotLearned, Learning, Mastered }
    public enum Outcome { Playing, Victory, Defeat }
}
