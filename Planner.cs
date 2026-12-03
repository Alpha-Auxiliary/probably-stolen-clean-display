using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanDisplay
{
    public sealed class Stock
    {
        public string Name, Origin;
        public string[] Tags, WaterVotes = Array.Empty<string>();
        public int Rank, Value, Width, Height;
        public bool Displayed;
        public bool[,] Footprint;
        public bool Occupies(int x,int y)=>Footprint==null || Footprint[x,y];
        public int Area=>Footprint==null ? Width*Height : Footprint.Cast<bool>().Count(cell=>cell);
    }

    public sealed class Layout
    {
        public List<Stock> Items;
        public int Coverage;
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
        public static bool Exclude(bool stolen,bool contraband,int restricted=0,bool covered=false)
            =>stolen || contraband || (restricted>0 && !covered);
        public static bool CanSuggestLabel(bool hasTool,bool acceptsTarget,bool editable,bool offersPure)
            =>hasTool && acceptsTarget && editable && offersPure;
        public static bool StackColumns(float width,float textSize)=>width<Math.Max(1,textSize)*22;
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

        // Conservative first-fit with current bounding rectangles and the live cabinet mask.
        // Rules specific to item state and any necessary rearrangement still need player confirmation.
        static bool Fits(List<Stock> items,int width,int height,bool[,] cells)
        {
            var free=cells==null ? new bool[width,height] : (bool[,])cells.Clone();
            if(cells==null) for(int x=0;x<width;x++) for(int y=0;y<height;y++) free[x,y]=true;
            foreach(var item in items.OrderByDescending(i=>i.Width*i.Height))
            {
                bool placed=false;
                for(int y=0;y<=height-item.Height && !placed;y++)
                for(int x=0;x<=width-item.Width && !placed;x++)
                {
                    if(item.Width<=0 || item.Height<=0 || item.Area==0) return false;
                    bool ok=true;
                    for(int j=0;j<item.Height && ok;j++) for(int k=0;k<item.Width;k++) if(item.Occupies(k,j) && !free[x+k,y+j]) {ok=false;break;}
                    if(!ok) continue;
                    for(int j=0;j<item.Height;j++) for(int k=0;k<item.Width;k++) if(item.Occupies(k,j)) free[x+k,y+j]=false;
                    placed=true;
                }
                if(!placed) return false;
            }
            return true;
        }

        public static Layout Search(List<Stock> stock,int slots,int day,int appeal,bool intro,string region,string category,int width,int height,bool[,] cells=null)
            =>Search(stock,slots,day,appeal,intro,Selection(region),Selection(category),width,height,cells);

        public static Layout Search(List<Stock> stock,int slots,int day,int appeal,bool intro,HashSet<string> regions,HashSet<string> categories,int width,int height,bool[,] cells=null)
        {
            var original=stock.Where(s=>s.Displayed).ToList();
            Layout Eval(List<Stock> a)=>Evaluate(a,original,slots,day,appeal,intro,regions,categories);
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
                    var list=new List<Stock>(state.Items);
                    if(!list.Remove(item))
                    {
                        if(item.Width<=0 || item.Height<=0 || item.Width>width || item.Height>height) continue;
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
            return best;
        }
    }
}
