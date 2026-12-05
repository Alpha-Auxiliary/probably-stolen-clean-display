using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanDisplay
{
    public sealed class Stock
    {
        public string Name, Origin, Id, LampTarget;
        public bool Certificate;
        public string[] Tags, WaterVotes = Array.Empty<string>();
        public int Rank, Value, Width, Height;
        public bool Displayed, FixedInCase;
        public Lazy<List<int[]>> Positions;
        public bool[,] Footprint;
        public bool Occupies(int x,int y)=>Footprint==null || Footprint[x,y];
        public int Area=>Footprint==null ? Width*Height : Footprint.Cast<bool>().Count(cell=>cell);
    }

    public sealed class Layout
    {
        public List<Stock> Items;
        public int Coverage;
        public readonly HashSet<string> People=new HashSet<string>();
        public readonly List<(Stock Lamp,string Target)> LampChanges=new List<(Stock,string)>();
        public readonly HashSet<string> CoveredRegions=new HashSet<string>(), CoveredCategories=new HashSet<string>();
        public int Matches, Partial, Moves, Gap;
        public double Quality;
        public string Details;
        public readonly List<(string Type,int Tier,string Faction)> Buyers=new List<(string,int,string)>();
        public int ValueNeeded,DaysNeeded,RankNeeded;
        public bool Tied;
    }

    public static class Planner
    {
        public static bool IsOptionalDisplayItem(string id)=>id=="black_lamp" || id=="cert4" || id=="scav_token";
        public static bool Exclude(bool stolen,bool contraband,int restricted=0,bool covered=false)
            =>stolen || contraband || (restricted>0 && !covered);
        public static bool CanSuggestLabel(bool hasTool,bool acceptsTarget,bool editable,bool offersPure)
            =>hasTool && acceptsTarget && editable && offersPure;
        public static bool StackColumns(float width,float textSize)=>width<Math.Max(1,textSize)*22;
        // The game picks one id per ranked category slot from the tier's pool (RNG.GetRandomIntExculsive),
        // so a specific visitor is reached with 1-(1-1/pool)^slots when several slots share the pool.
        public static int PickChance(int pool,int slots)
            =>pool<=0 || slots<=0?0:(int)Math.Round(100*(1-Math.Pow(1-1.0/pool,slots)));
        public static bool Chinese(string locale)=>(locale??"").StartsWith("zh",StringComparison.OrdinalIgnoreCase);
        public static string DisplayName(string name,string key,string fallback)
        {
            if (string.IsNullOrWhiteSpace(name) || name==key || name.Contains("_") || name.Contains("[LocHelper]") ||
                name.IndexOf("No translation",StringComparison.OrdinalIgnoreCase)>=0) return fallback;
            return name;
        }
        public static readonly string[] Types = "FOOD MEDICAL MATERIAL HOUSEHOLD_GOOD SUBSTANCE WEAPON WATER ARMOR TOOL MODULE AMMUNITION".Split(' ');
        // Factions in the individual client factories, in basic / intermediate / advanced order.
        static string Region(string type, int tier)
        {
            if (tier < 3 || new[]{"MATERIAL","MODULE","TOOL","ENERGY_CELL"}.Contains(type)) return "下层";
            return "上层";
        }

        public static string BuyerPool(string type,int tier)
        {
            string[] tiers;
            switch(type)
            {
                case "FOOD": tiers=new[]{"spacerFoodI / hungrySpacer / spacerChef","expeditionSupplier","privateChef"};break;
                case "WATER": tiers=new[]{"thirstySpacer / scavWaterShopper","waterSpace2","waterStockpiler"};break;
                case "MEDICAL": tiers=new[]{"spacerMedical / sickChildCaretaker / lowLevelDoctor","中层区护士（clinicNurse）","hospitalAdmin"};break;
                case "HOUSEHOLD_GOOD": tiers=new[]{"spacerHouseholdItem / youngSpacerHousehold / familyMother","citizenHousehold","upperMaid"};break;
                case "SUBSTANCE": tiers=new[]{"desperateAddict","wornOutSpacer","upperLevelHedonist"};break;
                case "WEAPON": case "ARMOR": case "AMMUNITION": tiers=new[]{"scavenger","selfDefenseEnthusiast","privateSecurityContractor"};break;
                default: tiers=new[]{"lowerRepairman / scrap_byer / maintenanceWorker","lowerInventor","stationEngineer"};break;
            }
            return tiers[tier-1];
        }

        public static int Tier(string type, int value, int day, int appeal, string water)
        {
            bool pure = type == "WATER" && water == "pure";
            bool fine = type == "WATER" && water == "fine";
            if (day >= 14 && (pure || value >= (type == "HOUSEHOLD_GOOD" ? 300 : 350))) return 3;
            if ((day >= 0 && (value >= 145 || pure || fine)) || appeal >= 400 || type == "MODULE" || type == "TOOL") return 2;
            return 1;
        }

        public static Layout Evaluate(List<Stock> items, IEnumerable<Stock> original, int slots, int day, int appeal, bool intro,
            string region, string category)=>Evaluate(items,original,slots,day,appeal,intro,Selection(region),Selection(category));

        static HashSet<string> Selection(string key)=>key=="不限"?new HashSet<string>():new HashSet<string>{key};

        static Layout Evaluate(List<Stock> items,IEnumerable<Stock> original,int slots,int day,int appeal,bool intro,
            HashSet<string> regions,HashSet<string> categories)
        {
            var ranks = new Dictionary<string,int>();
            void Add(string tag, int value) { ranks.TryGetValue(tag,out int old); ranks[tag] = old + value; }
            foreach (var s in items)
                foreach (var t in s.Tags)
                {
                    if (Types.Contains(t)) Add(t,s.Rank);
                    if (t == "WATER_RATION") Add("WATER",s.Rank);
                    if (t == "ENERGY_CELL" && !s.Tags.Contains("MATERIAL")) Add("MATERIAL",s.Rank);
                }
            var water = items.SelectMany(s => s.WaterVotes.Select(w => (key:w, s.Value)))
                .GroupBy(p=>p.key).OrderByDescending(g=>g.Sum(p=>p.Value)).FirstOrDefault()?.Key;
            var result = new Layout { Items=items, Moves=original.Except(items).Count()+items.Except(original).Count() };
            if (appeal < 100 || (intro && day == 1)) { result.Details=appeal<100 ? "吸引力还差 "+(100-appeal) : "序章首日不开类别客位"; return result; }
            var lines = new List<string>();
            var ranked = ranks.Where(p=>p.Value>0).OrderByDescending(p=>p.Value).ToList();
            foreach(var p in ranked.Take(slots))
            {
                int value=items.Where(s=>s.Tags.Contains(p.Key) || (p.Key=="MATERIAL" && s.Tags.Contains("ENERGY_CELL"))).Sum(s=>s.Value);
                int tier=Tier(p.Key,value,day,appeal,water);
                string faction=Region(p.Key,tier);
                bool cat=categories.Count==0 || categories.Contains(p.Key);
                bool reg=regions.Count==0 || regions.Contains(faction);
                result.Buyers.Add((p.Key,tier,faction));
                if(cat && reg) { result.Matches++; result.Quality+=tier;
                    if(categories.Contains(p.Key)) result.CoveredCategories.Add(p.Key);
                    if(regions.Contains(faction)) result.CoveredRegions.Add(faction); }
                if(cat && categories.Count!=0 || reg && regions.Count!=0) result.Partial++;
                string gap="";
                if(cat && regions.SetEquals(new[]{"上层"}) && faction!="上层" && !new[]{"MATERIAL","MODULE","TOOL"}.Contains(p.Key))
                {
                    int missing=Math.Max(0,(p.Key=="HOUSEHOLD_GOOD"?300:350)-value);
                    if(p.Key=="WATER" && water=="pure") missing=0;
                    result.Gap+=missing;
                    result.ValueNeeded=missing; result.DaysNeeded=Math.Max(0,14-day);
                    gap="；高档还差价值 "+missing+"、天数 "+Math.Max(0,14-day);
                }
                lines.Add(p.Key+"  排名值 "+p.Value+" / 当前值 "+value+" / "+tier+"档 / "+faction+" / "+BuyerPool(p.Key,tier)+gap);
            }
            result.Coverage=result.CoveredCategories.Count+result.CoveredRegions.Count;
            foreach(string category in categories.Where(c=>Types.Contains(c) && !ranked.Take(slots).Any(p=>p.Key==c)))
            {
                ranks.TryGetValue(category,out int score);
                int cutoff=ranked.Take(slots).Select(p=>p.Value).DefaultIfEmpty(0).Last();
                int gap=Math.Max(1,cutoff-score+1);
                result.Gap+=gap;
                if(categories.Count==1) result.RankNeeded=gap;
                lines.Add(category+" 要稳进入选区，议价值仍差 "+result.Gap);
            }
            if(lines.Count==0) lines.Add("还没有正议价值的主类别入选"); 
            if(categories.Contains("MATERIAL") && regions.SetEquals(new[]{"上层"})) lines.Add("当前材料买家池三个档位都属于下层");
            if(regions.Contains("中层")) lines.Add("当前类别买家工厂中未核实中层映射");
            result.Tied=ranked.Count>slots && slots>0 && ranked[slots-1].Value==ranked[slots].Value;
            if(result.Tied) lines.Add("截止位并列，按当前枚举顺序估算");
            result.Details=string.Join("\n",lines);
            return result;
        }

        public static IEnumerable<T> AccessibleTools<T>(IEnumerable<T> roots, Func<T,bool> owned,
            Func<T,bool> box,Func<T,IEnumerable<T>> unlocked,Func<T,bool> machine) where T:class
        {
            var seen=new HashSet<T>();
            var stack=new Stack<T>(roots);
            while(stack.Count>0)
            {
                var item=stack.Pop();
                if(item==null || !seen.Add(item) || !owned(item)) continue;
                if(machine(item)) yield return item;
                if(box(item)) foreach(var child in unlocked(item)) stack.Push(child);
            }
        }

        public static IEnumerable<string> Moves(IEnumerable<Stock> items,bool add,bool chinese)
        {
            foreach(var group in items.GroupBy(i=>(i.Origin,i.Name)))
            {
                int count=group.Count();
                string number=count==2?"两":count==1?"一":count.ToString();
                string name=group.Key.Name;
                if(chinese) yield return add?"请从"+group.Key.Origin+"里拿出"+number+"件「"+name+"」，放进展示柜。":"请从展示柜里取出"+number+"件「"+name+"」。";
                else yield return add?"Move "+count+" × "+name+" from "+group.Key.Origin+" into the display case.":"Remove "+count+" × "+name+" from the display case.";
            }
        }

        public static bool Fits(List<Stock> items,int width,int height,bool[,] cells,Dictionary<Stock,int[]> placements=null)
        {
            var free=cells==null?new bool[width,height]:(bool[,])cells.Clone();
            if(cells==null) for(int y=0;y<height;y++) for(int x=0;x<width;x++) free[x,y]=true;
            IEnumerable<int[]> Positions(Stock item)
            {
                if(item.Positions!=null){
                    foreach(var slot in item.Positions.Value) yield return slot;
                    yield break;
                }
                if(item.Width<=0 || item.Height<=0) yield break;
                for(int y=0;y+item.Height<=height;y++) for(int x=0;x+item.Width<=width;x++)
                {
                    var points=new List<int>();
                    for(int j=0;j<item.Height;j++) for(int k=0;k<item.Width;k++)
                        if(item.Occupies(k,j)) points.Add((y+j)*width+x+k);
                    if(points.Count>0) yield return points.ToArray();
                }
            }
            var ordered=items.OrderByDescending(i=>i.Displayed).ThenByDescending(i=>i.Area).ToList();
            int budget=4096;
            bool Place(int index)
            {
                if(index==ordered.Count) return true;
                foreach(var points in Positions(ordered[index]))
                {
                    if(--budget<0) break;
                    if(points.Length==0 || points.Any(n=>n<0 || n>=width*height || !free[n%width,n/width])) continue;
                    foreach(int n in points) free[n%width,n/width]=false;
                    if(Place(index+1))
                    {
                        if(placements!=null) placements[ordered[index]]=points;
                        return true;
                    }
                    foreach(int n in points) free[n%width,n/width]=true;
                }
                return false;
            }
            return Place(0);
        }

        public static Layout Search(List<Stock> stock,int slots,int day,int appeal,bool intro,string region,string category,int width,int height,bool[,] cells=null)
            =>Search(stock,slots,day,appeal,intro,Selection(region),Selection(category),width,height,cells);

        public static Layout Search(List<Stock> stock,int slots,int day,int appeal,bool intro,HashSet<string> regions,HashSet<string> categories,int width,int height,bool[,] cells=null,Action<Layout> score=null)
        {
            var original=stock.Where(s=>s.Displayed).ToList();
            Layout Eval(List<Stock> a)
            {
                var layout=Evaluate(a,original,slots,day,appeal,intro,regions,categories);
                score?.Invoke(layout);
                return layout;
            }
            var best=Eval(original);
            IEnumerable<Layout> Order(IEnumerable<Layout> rows)=>rows.OrderByDescending(r=>r.Coverage).ThenByDescending(r=>r.Matches).ThenByDescending(r=>r.Quality)
                .ThenByDescending(r=>r.Partial).ThenBy(r=>r.Gap).ThenBy(r=>r.Items.Sum(i=>i.Area)).ThenBy(r=>r.Moves);
            var beam=new List<Layout>{best};
            var seen=new HashSet<string>{string.Join(",",original.Select(x=>stock.IndexOf(x)))};
            int budget=1800;
            for(int depth=0;depth<5 && budget>0;depth++)
            {
                var next=new List<Layout>();
                foreach(var state in beam)
                foreach(var item in stock)
                {
                    if(budget==0) break;
                    if(item.FixedInCase) continue;
                    var list=new List<Stock>(state.Items);
                    if(!list.Remove(item))
                    {
                        if(item.Width<=0 || item.Height<=0) continue;
                        list.Add(item);
                        if (!Fits(list,width,height,cells)) continue;
                    }
                    string key=string.Join(",",list.Select(x=>stock.IndexOf(x)));
                    if(!seen.Add(key)) continue;
                    budget--;
                    next.Add(Eval(list));
                }
                if(next.Count==0) break;
                beam=Order(next).Take(12).ToList();
                best=Order(new[]{best,beam[0]}).First();
            }
            return score!=null && best.Coverage==0 ? Eval(original) : best;
        }
    }
}
