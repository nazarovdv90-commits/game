using System;
using System.Collections.Generic;

// Provisional game rules, not a medical, genetic or demographic model.
public static class Demography
{
    public const int PregnancyDays = 120; // Four 30-day prototype months.
    public const int AdultYears = 18;
    public const int PopulationLimit = 60;
    public const int RecoveryDays = 180;
    public static readonly string[] DiseaseNames = {
        "Сезонная аллергия", "Контактный дерматит", "Близорукость", "Слепота",
        "Бесплодие", "Слабая астма", "Тяжёлая болезнь сердца", "Тяжёлая болезнь крови"
    };
    // These four illustrative conditions can be inherited from 1st/2nd/3rd generation ancestors.
    static readonly bool[] Heritable = { false, false, true, true, true, true, true, true };
    static readonly double[] InheritanceChance = { .25, .125, .03125 };

    public sealed class Person
    {
        public bool Female;
        public int BirthDay, Intelligence, Strength, Dexterity, Fertility;
        public int[] Diseases;
        public Person Mother, Father, PregnancyFather;
        public int DueDay, NextPregnancyDay;
        public bool Pregnant { get { return PregnancyFather != null; } }
        public int Age(int day){return Math.Max(0,(day-BirthDay)/SeasonCalendar.DaysPerYear);}
        public bool Infertile { get { return Array.IndexOf(Diseases,4)>=0; } }
    }
    public static Person Create(Random random,bool female,int birthDay,Person mother=null,Person father=null)
    {
        var p=new Person {Female=female,BirthDay=birthDay,Mother=mother,Father=father,
            Intelligence=random.Next(1,101),Strength=random.Next(1,101),Dexterity=random.Next(1,101),Fertility=random.Next(1,11)};
        var diseases=new List<int>();
        if(mother!=null && father!=null){
            for(int disease=0;disease<DiseaseNames.Length;disease++){
                if(!Heritable[disease])continue;
                double chance=InheritedProbability(mother,father,disease);
                if(random.NextDouble()<chance)diseases.Add(disease);
            }
            // Keep exactly two conditions, selecting randomly if more than two are inherited.
            while(diseases.Count>2)diseases.RemoveAt(random.Next(diseases.Count));
        }
        while(diseases.Count<2){int d=random.Next(DiseaseNames.Length);if(!diseases.Contains(d))diseases.Add(d);}
        p.Diseases=diseases.ToArray();return p;
    }
    public static double InheritedProbability(Person mother,Person father,int disease)
    {
        // One independent opportunity per affected ancestor, per generation.
        double noTransmission=1.0;
        var generation=new List<Person>{mother,father};
        var seen=new HashSet<Person>();
        for(int g=0;g<InheritanceChance.Length;g++){
            var next=new List<Person>();
            foreach(var ancestor in generation){
                if(ancestor==null||!seen.Add(ancestor))continue;
                if(ancestor.Diseases!=null && Array.IndexOf(ancestor.Diseases,disease)>=0)noTransmission*=1.0-InheritanceChance[g];
                if(ancestor.Mother!=null)next.Add(ancestor.Mother);if(ancestor.Father!=null)next.Add(ancestor.Father);
            }
            generation=next;
        }
        return 1.0-noTransmission;
    }
    static HashSet<Person> Ancestors(Person p,int depth)
    {
        var found=new HashSet<Person>();var level=new List<Person>{p};
        for(int i=0;i<=depth;i++){
            var next=new List<Person>();foreach(var n in level){
                if(n==null||!found.Add(n))continue;
                if(n.Mother!=null)next.Add(n.Mother);if(n.Father!=null)next.Add(n.Father);
            }level=next;
        }return found;
    }
    public static bool Related(Person a,Person b)
    {
        if(a==null||b==null)return false;
        var first=Ancestors(a,2);first.IntersectWith(Ancestors(b,2));return first.Count>0;
    }
    public static bool TryConceive(Person mother,Person father,int day,Random random)
    {
        if(mother==null||father==null||!mother.Female||father.Female||mother.Pregnant||mother.Infertile||father.Infertile||
           mother.Age(day)<AdultYears||father.Age(day)<AdultYears||day<mother.NextPregnancyDay||Related(mother,father))return false;
        // Monthly attempt, provisional and intentionally modest; higher fertility raises the chance.
        double chance=.05*(mother.Fertility+father.Fertility)/20.0;
        if(random.NextDouble()>=chance)return false;
        mother.PregnancyFather=father;mother.DueDay=day+PregnancyDays;return true;
    }
}
