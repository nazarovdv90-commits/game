using System;

// Small serializable RNG for continuing the same sequence after reload.
public sealed class WorldRandom : Random
{
    uint state;
    public uint State { get { return state; } set { state=value==0?2463534242u:value; } }
    public WorldRandom(int seed){State=unchecked((uint)seed);}
    uint NextBits(){uint x=state;x^=x<<13;x^=x>>17;x^=x<<5;state=x;return x;}
    public override double NextDouble(){return NextBits()/4294967296.0;}
    public override int Next(){return (int)(NextBits()&0x7fffffffu);}
    public override int Next(int maxValue){if(maxValue<0)throw new ArgumentOutOfRangeException();return (int)(NextDouble()*maxValue);}
    public override int Next(int minValue,int maxValue){if(minValue>maxValue)throw new ArgumentOutOfRangeException();return minValue+(int)(NextDouble()*((long)maxValue-minValue));}
}
