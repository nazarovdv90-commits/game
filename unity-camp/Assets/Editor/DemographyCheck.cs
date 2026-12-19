using System;
using UnityEditor;
using UnityEngine;

public static class DemographyCheck
{
    sealed class ZeroRandom : System.Random { public override double NextDouble(){return 0.0;} }
    [MenuItem("Far Horizon/Check demography")]
    public static void Run()
    {
        try
        {
            var rng=new System.Random(23);
            var mother=Demography.Create(rng,true,1-25*360);var father=Demography.Create(rng,false,1-25*360);
            mother.Diseases=new[]{0,1};father.Diseases=new[]{0,1};
            Require(mother.Age(1)==25&&mother.Age(361)==26,"Age progression");
            Require(Demography.TryConceive(mother,father,1,new ZeroRandom()),"Conception");
            Require(mother.DueDay==121&&mother.Pregnant,"Four month pregnancy");
            Require(!Demography.TryConceive(mother,father,1,new ZeroRandom()),"Duplicate pregnancy");
            var child=Demography.Create(rng,false,121,mother,father);
            Require(child.Mother==mother&&child.Father==father&&Demography.Related(child,mother),"Parent links");
            var sibling=Demography.Create(rng,true,121,mother,father);
            Require(Demography.Related(child,sibling),"Sibling relation");
            Require(child.Diseases.Length==2&&child.Diseases[0]!=child.Diseases[1],"Disease count");
            Require(child.Intelligence>=1&&child.Intelligence<=100&&child.Strength>=1&&child.Strength<=100&&child.Dexterity>=1&&child.Dexterity<=100&&child.Fertility>=1&&child.Fertility<=10,"Attribute bounds");
            mother.Diseases=new[]{2,0};father.Diseases=new[]{0,1};
            Require(Math.Abs(Demography.InheritedProbability(mother,father,2)-.25)<.000001,"Parent inheritance");
            var clean=Demography.Create(rng,true,1);clean.Diseases=new[]{0,1};clean.Mother=mother;
            Require(Math.Abs(Demography.InheritedProbability(clean,father,2)-.125)<.000001,"Grandparent inheritance");
            Debug.Log("Far Horizon: demography checks passed.");
            EditorUtility.DisplayDialog("Far Horizon","Проверка демографии пройдена. Игровой процесс и интерфейс требуют отдельной проверки.","OK");
        }
        catch(Exception e){Debug.LogError("Demography check: "+e);EditorUtility.DisplayDialog("Far Horizon",e.Message,"OK");}
    }
    static void Require(bool valid,string message){if(!valid)throw new InvalidOperationException(message);}
}
