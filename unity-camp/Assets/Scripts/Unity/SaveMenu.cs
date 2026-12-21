using UnityEngine;
using System;
using System.IO;

namespace DalnyRubezh
{
    public partial class GameHud
    {
        const int SlotCount=5;
        readonly string[] slotInfo=new string[SlotCount];
        readonly bool[] occupiedSlots=new bool[SlotCount];
        int confirmSlot=-1;
        bool saving;
        string recentFile;
        bool scanned;
        internal string testSaveFolder;
        GameSim CurrentCamp => c.Sim ?? c.Suspended;

        string SlotFile(int i) => Path.Combine(testSaveFolder ?? Application.persistentDataPath,
            i==0 ? Path.GetFileName(Chronicle.FileName) : "camp-slot-"+(i+1)+".json");

        string LatestSlot(){
            if(!scanned)ScanSlots();
            return recentFile;
        }

        void ScanSlots(){
            recentFile=null;scanned=true;
            var latest=DateTime.MinValue;
            for(int i=0;i<SlotCount;i++){
                string path=SlotFile(i);
                occupiedSlots[i]=File.Exists(path);
                slotInfo[i]="Свободно";
                if(!occupiedSlots[i])continue;
                try{
                    var time=File.GetLastWriteTime(path);
                    var book=JsonUtility.FromJson<Chronicle>(File.ReadAllText(path));
                    int size=book.version==2?WorldMap.LegacySize:book.size;
                    slotInfo[i]=Loc.BiomeName((Biome)book.biome)+"   ·   Мир "+book.seed+"   ·   "+WorldMap.SizeName(size)
                        +"   ·   "+(book.south?"Юг":"Север")
                        +"\n"+time.ToString("dd.MM.yyyy   HH:mm")+(string.IsNullOrEmpty(book.savedMoment)?"":"   /   "+book.savedMoment);
                    if(time>latest){latest=time;recentFile=path;}
                }catch(Exception){slotInfo[i]="Не удалось прочитать файл";}
            }
        }

        internal void OpenSaves(bool write){
            saving=write;fileError="";confirmSlot=-1;ScanSlots();
            if(c.InMenu)front=Front.Saves;
            else {c.Paused=true;c.Overlay=Overlay.Saves;}
        }
        void BackFromSaves(){
            fileError="";
            if(confirmSlot>=0){confirmSlot=-1;return;}
            if(c.InMenu)ResetFront();else c.Overlay=Overlay.Pause;
        }
        internal void PickSlot(int i){
            fileError="";
            if(saving && CurrentCamp==null)return;
            if((saving?occupiedSlots[i]:CurrentCamp!=null) && confirmSlot!=i){confirmSlot=i;return;}
            confirmSlot=-1;
            if(!saving){ResumeCamp(SlotFile(i));return;}
            try{
                CurrentCamp.Book.savedMoment="День "+CurrentCamp.Cal.DayNumber+"   "+CurrentCamp.Cal.TimeText();
                CurrentCamp.Book.Write(SlotFile(i));
                scanned=false;
                if(c.InMenu){ResetFront();fileError="Игра сохранена в ячейке "+(i+1)+".";}
                else {c.Overlay=Overlay.None;c.ShowToast("Игра сохранена в ячейке "+(i+1)+". Пробел — продолжить.");}
            }catch(Exception e){Debug.LogWarning(e);fileError="Ошибка записи. Проверьте свободное место и доступ к папке.";}
        }
        void DrawSaves(){
            if(confirmSlot>=0){
                var box=Window(510,194,(saving?"Перезаписать ячейку ":"Загрузить игру из ячейки ")+(confirmSlot+1)+"?");
                FitLabel(new Rect(box.x+20,box.y+55,470,55),saving?"Текущая запись в этой ячейке будет заменена.":"Несохранённые изменения в текущей партии будут потеряны.",lbl);
                if(Btn(new Rect(box.x+20,box.y+130,224,42),"Отмена"))BackFromSaves();
                else if(Btn(new Rect(box.x+262,box.y+130,224,42),saving?"Перезаписать":"Загрузить",true,btn,Ochre))PickSlot(confirmSlot);
                return;
            }
            var r=Window(676,530,saving?"Сохранить игру":"Загрузить игру");
            if(Btn(new Rect(r.xMax-133,r.y+10,115,31),"Назад   ·   Esc",true,btnSm)){BackFromSaves();return;}
            bool canSave=CurrentCamp!=null;
            string hint=saving ? canSave ? "Мир "+CurrentCamp.Map.Seed+"   ·   День "+CurrentCamp.Cal.DayNumber+"   ·   "+CurrentCamp.Cal.TimeText()
                : "Сначала начните новую игру или загрузите стоянку." : "Выберите сохранённую стоянку.";
            FitLabel(new Rect(r.x+18,r.y+53,638,28),hint,lbl);
            for(int i=0;i<SlotCount;i++){
                float x=r.x+18,y=r.y+92+i*78;
                Fill(new Rect(x,y,640,72),new Color(.15f,.17f,.15f));
                FitLabel(new Rect(x+10,y,48,72),(i+1).ToString("00"),Mk(21,Ochre,FontStyle.Bold,TextAnchor.MiddleCenter));
                Fill(new Rect(x+66,y+14,1,44),new Color(.46f,.38f,.24f));
                FitLabel(new Rect(x+86,y+4,388,64),slotInfo[i],Mk(14,occupiedSlots[i]?Cream:Dim,FontStyle.Normal,TextAnchor.MiddleLeft));
                if(!saving && !occupiedSlots[i])continue;
                if(Btn(new Rect(x+486,y+16,140,40),saving?"Сохранить":"Загрузить",!saving || canSave,btn,!saving || (canSave && !occupiedSlots[i]) ? (Color?)Ochre : null)){PickSlot(i);return;}
            }
            FitLabel(new Rect(r.x+18,r.y+488,640,32),fileError,warn);
        }
    }
}
