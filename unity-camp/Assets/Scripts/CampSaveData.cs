using System;
using UnityEngine;

[Serializable] public sealed class CampSaveData
{
    public int version=1,generatorVersion,seed,day,health,zoneIndex,zoneX,zoneZ,era,speedIndex;
    public float dayTime,yaw,pitch,distance;
    public bool hasZone,paused,finished,success;
    public long startedUtcTicks;
    public uint randomState;
    public Vector3 cameraTarget;
    public int[] stocks,nodeAmounts;
    public SavedResident[] residents;
    public SavedBuilding[] buildings;
    public SavedRiver[] rivers;
}
[Serializable] public sealed class SavedResident
{
    public Vector3 position,home;
    public bool female,child,returning;
    public int displayNumber,portraitIndex,modelVariant,birthDay,intelligence,strength,dexterity,fertility;
    public int mother=-1,father=-1,pregnancyFather=-1,dueDay,nextPregnancyDay,target=-1,buildTarget=-1;
    public int[] diseases;
    public string portraitGroup;
    public float heightOffset,phase,work;
}
[Serializable] public sealed class SavedBuilding
{
    public Vector3 position;public int type,level,priorityCode;public float work;public bool complete,upgrading;
}
[Serializable] public sealed class SavedRiver { public float[] depth,flux; }
