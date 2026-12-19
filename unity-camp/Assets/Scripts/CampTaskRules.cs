// Task priority is selected by the player; workers are chosen autonomously.
// The distance tie-break is a temporary prototype heuristic, not an approved specification formula.
public static class CampTaskRules
{
    public static bool IsPreferred(int priority,float distanceSquared,int bestPriority,float bestDistanceSquared)
    {
        return priority>0 && (priority>bestPriority || (priority==bestPriority && distanceSquared<bestDistanceSquared));
    }
    // Zero indicates a save created before priority support; default to medium.
    public static int DecodePriority(int code){return code==0?1:code-1;}
    public static int EncodePriority(int priority){return priority+1;}
    public static bool ValidPriorityCode(int code){return code>=0 && code<=3;}
}
