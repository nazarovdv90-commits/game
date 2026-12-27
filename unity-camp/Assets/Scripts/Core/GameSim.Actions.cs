using System;
using System.Collections.Generic;
using UnityEngine;

namespace DalnyRubezh
{
    /// <summary>Действия игрока: он задаёт цель и место. Исполнителей выбирают жители (GameSim.Behaviour.cs).</summary>
    public partial class GameSim
    {
        public static bool Obtainable(Item i)
        {
            return i==Item.Cord||i==Item.Flake||i==Item.Hide||i == Item.Branches || i == Item.Stones || i == Item.Logs || i == Item.Boughs || i == Item.DryGrass;
        }

        /// <summary>Строки окна требований: чего не хватает. Пустой список - всё есть.</summary>
        public List<string> Missing(Recipe r)=>Missing(r,Materials(r));

        List<string> Missing(Recipe r,IReadOnlyList<RecipeItem> items)
        {
            var l = new List<string>();
            foreach (var it in items)
            {
                float have = Camp.Get(it.Item);
                if (have + 0.001f < it.Qty)
                    l.Add(MaterialName(it.Item) + ": нужно " + it.Qty + ", есть " + have.ToString("0") + (Obtainable(it.Item) ? "" : " (в прототипе нет источника)"));
            }
            if (r.NeedFire && !FireMastered)
                l.Add("навык «Освоение огня»: опытов " + Skills[SkillId.Fire].Actions + " из 3 (камни и "+MaterialName(Tinder)+")");
            return l;
        }

        public string PlacementProblem(Vector2 p)
        {
            int x = (int)p.x, y = (int)p.y;
            if (Map.In(x,y) && Map.CutOff(p)) return WorldMap.NoRoute;
            if (!Map.In(x, y) || !Map.Passable(x, y)) return "Здесь нельзя строить: вода или овраг.";
            int i = y * Map.N + x;
            if (!Map.Explored[i]) return "Место не разведано.";
            if (!Map.Reach[i]) return "К этому месту нет прохода.";
            if(Map.Relief[i]==Landform.Ford)return "Брод нужен для переправы.";
            if (Map.T[i] == TerrainType.Steep) return "Слишком крутой склон.";
            foreach (var b in Camp.Buildings) if (Vector2.Distance(b.Pos, p) < 3.5f) return "Слишком близко к другой постройке.";
            return null;
        }

        /// <summary>Ставит постройку и создаёт задачу. Материалы резервируются сразу (упрощение прототипа).</summary>
        public string TryPlace(Recipe r, Vector2 pos)=>Place(r,pos,r==Recipe.Shelter?Map.Housing.Id:0);

        internal string Place(Recipe r,Vector2 pos,int planId)
        {
            var plan=r==Recipe.Shelter && planId!=0?HousingPlan.ById(planId):null;
            var name=plan==null?r.Name:plan.Name;
            IReadOnlyList<RecipeItem> items=plan!=null?plan.Shelter:r==Recipe.Shelter?r.Items:Materials(r);
            if (!r.Buildable) return r.UnavailableWhy;
            if(r==Recipe.Bowl)return "Чашу изготавливают в лагере.";
            var miss = Missing(r,items);
            if (miss.Count > 0) return "Не хватает: " + string.Join("; ", miss.ToArray());
            string prob = PlacementProblem(pos);
            if (prob != null) return prob;
            foreach (var it in items) Camp.Take(it.Item, it.Qty);
            var b = new Building { Id = BuildSeq++, Kind = r.Kind, Pos = new Vector2(Mathf.Floor(pos.x) + 0.5f, Mathf.Floor(pos.y) + 0.5f), LaborHours = r.Labor };
            Camp.Buildings.Add(b);
            var t = new WorkTask
            {
                Id = TaskSeq++, Kind = TaskKind.Build, Name = "Строительство: " + name, Site = b, Focus = b.Pos, Priority = 1
            };
            Tasks.Add(t); Record(new Order{kind="build",id=r==Recipe.Shelter?0:1,pos=pos,value=planId});
            Log("Заложено: " + name + ". Исполнителей выберут жители.");
            return null;
        }

        public WorkTask CreateGather(HashSet<int> cells, out string err)
        {
            err = null;
            if (cells.Count == 0) { err = "Зона пуста: закрасьте участок."; return null; }
            var t = new WorkTask { Id = TaskSeq++, Kind = TaskKind.Gather };
            var kinds = new List<string>(); Vector2 sum = Vector2.zero;
            foreach (int c in cells) sum += new Vector2(c % Map.N + 0.5f, c / Map.N + 0.5f);
            t.Focus = sum / cells.Count; t.Cells = cells;
            int known = 0;
            foreach (var o in Map.Objects)
            {
                if (o.Kind == ObjKind.Cave) continue;
                if (!cells.Contains(o.Cy * Map.N + o.Cx)) continue;
                t.Objs.Add(o);
                if (o.Depleted || HiddenGrass(o) || !Map.IsExplored(o.Pos)) continue;
                known++;
                string n = KindWord(o.Kind);
                if (!kinds.Contains(n)) kinds.Add(n);
            }
            if (known == 0) { err = "В зоне нет известных ресурсов. Отметьте другое место или сначала отправьте разведку."; TaskSeq--; return null; }
            if (ZoneCut(t)) { err=WorldMap.NoRoute; TaskSeq--; return null; }
            if (kinds.Count > 3) kinds = kinds.GetRange(0, 3);
            t.Name = "Сбор: " + string.Join(", ", kinds.ToArray());
            Tasks.Add(t); Record(new Order{kind="zone",cells=new List<int>(cells).ToArray()});
            Log("Отмечена зона сбора (" + cells.Count + " кл., ресурсов: " + known + ").");
            return t;
        }

        string KindWord(ObjKind k)
        {
            switch (k)
            {
                case ObjKind.BerryBush: return "ягоды";
                case ObjKind.RootPlant: return Recognized(k) ? "корнеплоды" : "неизвестные растения";
                case ObjKind.StoneCache: return "камни";
                case ObjKind.BranchGroup: return "ветки";
                case ObjKind.BoughGroup: return MaterialName(Item.Boughs);
                case ObjKind.GrassTuft: return "сухая трава";
                default: return MaterialName(Item.Logs);
            }
        }

        // ----- разведка -----
        public bool PreviewScout(Vector2 dest, PathInfo path, out float roundTripMin, out float provisions, out string err)
        {
            err = null; roundTripMin = 0f; provisions = 0f;
            if (!Map.FindPath(Camp.Pos, dest, path)) { err = path.Detour ?? "К этой точке нет прохода. Выберите другую."; return false; }
            roundTripMin = path.Minutes * 2f + GameConfig.ScoutSurveyMinutes;
            provisions = CountMeals(Cal.Minutes, roundTripMin) + GameConfig.ProvisionReserve;
            return true;
        }

        public WorkTask CreateScout(Vector2 dest, out string err)
        {
            var p = new PathInfo(); float rt, prov;
            if (!PreviewScout(dest, p, out rt, out prov, out err)) return null;
            var t = new WorkTask
            {
                Id = TaskSeq++, Kind = TaskKind.Scout, Dest = dest, Focus = dest, RoundTripMin = rt, ProvisionsNeed = prov,
                Name = "Разведка: " + Mathf.RoundToInt(Map.DistKm(Camp.Pos, dest) * 1000f) + " м от лагеря", Detour = p.Detour
            };
            Tasks.Add(t); Record(new Order{kind="scout",pos=dest});
            Log("Задана разведка. Запас в дорогу: " + prov.ToString("0") + " порц.");
            return t;
        }

        // ----- охота -----
        public WorkTask CreateHunt(HerdArea h, out string err)
        {
            err = null;
            if (h.Migrating) { err="Стадо в пути. Дождитесь остановки на новых угодьях."; return null; }
            if (!h.Confirmed) { err = "Охоту можно назначить только на разведанный ареал."; return null; }
            if (Map.CutOff(h.Center)) { err=WorldMap.NoRoute; return null; }
            if (h.Count <= 0) { err = "Ареал пуст."; return null; }
            foreach (var x in Tasks) if (x.Active && x.Kind == TaskKind.Hunt && x.Herd == h) { err = "Охота на этот ареал уже назначена."; return null; }
            var t = new WorkTask { Id = TaskSeq++, Kind = TaskKind.Hunt, Herd = h, Focus = h.Center, Name = "Охота: " + Loc.Species(h.Species).ToLower() };
            Tasks.Add(t); Record(new Order{kind="hunt",id=h.Id});
            Log("Назначена охота: " + Loc.Species(h.Species) + ". Охотников выберут жители.");
            return t;
        }

        public void SetPriority(WorkTask t, int p)
        {
            if (t.Kind != TaskKind.Build || t.Site == null || t.Site.Done) return;
            Record(new Order{kind="priority",id=t.Id,value=p}); t.Priority = Mathf.Clamp(p, 0, 2); t.Site.Priority = t.Priority;
        }

        /// <summary>Отмена - предложение прототипа (в PDF «если будет утверждено»). Для построек есть только приоритет 0.</summary>
        public void CancelTask(WorkTask t)
        {
            if (!t.Active || t.Kind == TaskKind.Build) return;
            Record(new Order{kind="cancel",id=t.Id}); t.Status = TaskStatus.Cancelled; t.Resolved = true;
            foreach (int id in new List<int>(t.Workers))
            {
                var s = Settlers[id];
                if(s.Stranded){
                    if(t.Kind==TaskKind.Scout || t.Kind==TaskKind.Hunt){
                        s.Next=t.Kind==TaskKind.Scout ? Arrive.ScoutHome : Arrive.HuntHome;
                        s.State=SState.Walking;
                    }else{ReleaseJob(s);s.State=SState.Idle;s.Next=Arrive.None;}
                    continue;
                }
                if (t.Kind == TaskKind.Scout)
                {
                    if (s.Next == Arrive.Scout)
                    {
                        s.Returning = true;
                        if (!StartWalk(s, Camp.Pos, Arrive.ScoutHome)) { s.Pos = Camp.Pos; FinishScout(s); }
                    }
                }
                else if (t.Kind == TaskKind.Hunt)
                {
                    if (s.Next == Arrive.Hunt)
                        if (!StartWalk(s, Camp.Pos, Arrive.HuntHome)) { s.Pos = Camp.Pos; OnArrive(s); }
                }
                else
                {
                    ReleaseJob(s);
                    if (s.Carrying) StartDeliver(s); else { s.State = SState.Idle; s.Next = Arrive.None; }
                }
            }
            Log("Задача отменена: " + t.Name + ".");
        }
    }
}
