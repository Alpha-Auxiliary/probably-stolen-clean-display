using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanDisplay
{
    public sealed class Visitor
    {
        public readonly string Id, NameKey, Route, ChineseNote, EnglishNote;
        public readonly int Tier;
        Visitor(string id,string key,string route,int tier,string chinese,string english)
        {
            Id=id; NameKey=key; Route=route; Tier=tier; ChineseNote=chinese; EnglishNote=english;
        }
        public static readonly Visitor[] All={
            new Visitor("spacerFoodI","name_spacer","FOOD",1,"买食物","food buyer"),
            new Visitor("hungrySpacer","name_hungry_spacer","FOOD",1,"买食物","food buyer"),
            new Visitor("spacerChef","name_spacer_cook","FOOD",1,"买食物","food buyer"),
            new Visitor("expeditionSupplier","name_expedition_supplier","FOOD",2,"买食物","food buyer"),
            new Visitor("privateChef","name_upper_private_chef","FOOD",3,"买食物","food buyer"),
            new Visitor("spacerMedical","name_injured_spacer","MEDICAL",1,"买医疗品","medical buyer"),
            new Visitor("sickChildCaretaker","name_sick_child_caretaker","MEDICAL",1,"买医疗品","medical buyer"),
            new Visitor("lowLevelDoctor","name_low_level_doctor","MEDICAL",1,"买医疗品","medical buyer"),
            new Visitor("clinicNurse","name_mid_level_nurse","MEDICAL",2,"买医疗品","medical buyer"),
            new Visitor("hospitalAdmin","name_upper_hospital_supplier","MEDICAL",3,"买医疗品","medical buyer"),
            new Visitor("thirstySpacer","name_thirsty_spacer","WATER",1,"买水","water buyer"),
            new Visitor("scavWaterShopper","name_scav","WATER",1,"买水","water buyer"),
            new Visitor("waterSpace2","name_spacer","WATER",2,"买水","water buyer"),
            new Visitor("waterStockpiler","name_water_stockpiler","WATER",3,"买水","water buyer"),
            new Visitor("spacerHouseholdItem","name_spacer","HOUSEHOLD_GOOD",1,"买日用品","household buyer"),
            new Visitor("youngSpacerHousehold","name_young_spacer","HOUSEHOLD_GOOD",1,"买日用品","household buyer"),
            new Visitor("familyMother","name_lower_level_parent","HOUSEHOLD_GOOD",1,"买日用品","household buyer"),
            new Visitor("citizenHousehold","name_citizen","HOUSEHOLD_GOOD",2,"买日用品","household buyer"),
            new Visitor("upperMaid","name_upper_level_servant","HOUSEHOLD_GOOD",3,"买日用品","household buyer"),
            new Visitor("desperateAddict","name_desperate_addict","SUBSTANCE",1,"买烟酒","alcohol and tobacco buyer"),
            new Visitor("wornOutSpacer","name_worn_out_spacer","SUBSTANCE",2,"买烟酒","alcohol and tobacco buyer"),
            new Visitor("upperLevelHedonist","name_upper_level_hedonist","SUBSTANCE",3,"买烟酒","alcohol and tobacco buyer"),
            new Visitor("scavenger","name_scavenger","WEAPON",1,"买武器装备","equipment buyer"),
            new Visitor("selfDefenseEnthusiast","name_self_defense_enthusiast","WEAPON",2,"买武器装备","equipment buyer"),
            new Visitor("privateSecurityContractor","name_private_security_contractor","WEAPON",3,"买武器装备","equipment buyer"),
            new Visitor("lowerRepairman","name_lower_level_repairman","MATERIAL",1,"买维修物资","repair supplies buyer"),
            new Visitor("scrap_byer","name_scrap_buyer","MATERIAL",1,"买维修物资","repair supplies buyer"),
            new Visitor("maintenanceWorker","name_maintenance_worker","MATERIAL",1,"买维修物资","repair supplies buyer"),
            new Visitor("lowerInventor","name_lower_level_inventor","MATERIAL",2,"买维修物资","repair supplies buyer"),
            new Visitor("stationEngineer","name_station_engineer","MATERIAL",3,"买维修物资","repair supplies buyer"),
            new Visitor("ulDiscerningShopper","name_upper_level_visitor","luxury",0,"挑选奢侈品","luxury shopper"),
            new Visitor("foodThief","name_food_thief","black_lamp",0,"应暗灯而来","dark lamp"),
            new Visitor("pettyThief","name_petty_thief","black_lamp",0,"应暗灯而来","dark lamp"),
            new Visitor("thief","name_thief","black_lamp",0,"应暗灯而来","dark lamp"),
            new Visitor("scavGeneral","name_scavenger","scav_token",0,"应信物而来","token invitation"),
            new Visitor("machine_scrapper","name_scrapper","sign_ruined_machine",0,"供应废弃机器","machine supplier"),
            new Visitor("scavAppraisalRandom","name_scavenger","certificate",0,"请求鉴定","appraisal request"),
            new Visitor("waterCompany","name_lower_levels_citizen","sign_water",0,"水公司供货","water company"),
            new Visitor("honestBadWaterSeller","name_scav","sign_water",0,"坦言水质差","poor water, disclosed"),
            new Visitor("waterSellerScav","name_scav","sign_water",0,"供应饮水","water supplier"),
            new Visitor("waterHishonestSellerScav","name_scav","sign_water",0,"隐瞒水质","misrepresents water quality"),
            new Visitor("scavGenericFoodSeller","name_scavenger","sign_food",0,"供应食物","food supplier"),
            new Visitor("thiefGenericFoodSeller","name_thief","sign_food",0,"供应食物","food supplier"),
            new Visitor("scavGenericMaterialSeller","name_scavenger","sign_material",0,"供应材料","materials supplier"),
            new Visitor("thiefGenericMaterialSeller","name_thief","sign_material",0,"供应材料","materials supplier"),
            new Visitor("scavGenericMedSeller","name_scavenger","sign_medical",0,"供应医疗品","medicine supplier"),
            new Visitor("thiefGenericMedSeller","name_thief","sign_medical",0,"供应医疗品","medicine supplier"),
            new Visitor("scavGenericHouseholdSeller","name_scavenger","sign_household",0,"供应日用品","household goods supplier"),
            new Visitor("thiefGenericHouseholdSeller","name_thief","sign_household",0,"供应日用品","household goods supplier"),
            new Visitor("ll_gun_buyer","name_lower_level_citizen","permit_gun_1",0,"订购枪械","gun order"),
            new Visitor("ll_gun_seller","name_lower_level_citizen","sign_firearm",0,"出售枪械","gun supplier"),
            new Visitor("merc_gun_buyer","name_mercenary","permit_gun_2",0,"订购枪械","gun order"),
            new Visitor("merc_gun_seller","name_mercenary","sign_firearm",0,"出售枪械","gun supplier"),
            new Visitor("ul_gun_buyer","name_upper_level_citizen","permit_gun_3",0,"订购枪械","gun order"),
            new Visitor("ul_gun_seller","name_upper_level_citizen","sign_firearm_heavy",0,"出售枪械","gun supplier"),
        };
        public bool IsGunBuyer=>Route.StartsWith("permit_gun_",StringComparison.Ordinal);
        public bool IsShoppingTarget=>Tier>0 || Route=="luxury" || IsGunBuyer;
        public int PoolSize=>Tier>0?All.Count(v=>v.Route==Route && v.Tier==Tier):1;
        public bool Uses(string type)=>Route==type || Route=="WEAPON" && (type=="ARMOR" || type=="AMMUNITION")
            || Route=="MATERIAL" && (type=="TOOL" || type=="MODULE");
        internal bool UsesStock(Stock item)=>item.Tags.Any(tag=>Uses(tag) ||
            (Route=="WATER" && tag=="WATER_RATION") || (Route=="MATERIAL" && tag=="ENERGY_CELL")) ||
            (Route=="WATER" && item.WaterVotes.Length>0);
    }

    public sealed class InvitationState
    {
        public int BlackMarket;
        public readonly HashSet<string> Blocked=new HashSet<string>();
    }

    public static class VisitorPlanner
    {
        static readonly HashSet<string> Empty=new HashSet<string>();
        static int LampChance(string id,int count,int rep)=>count==0?0:
            Math.Min(95,Math.Max(0,count*(id=="foodThief"?30:id=="pettyThief"?20:10)+rep/2));

        static bool RelevantTo(Stock item,Visitor[] selected)
        {
            if(item.Displayed) return true;
            foreach(var v in selected)
            {
                if(v.Tier>0 && v.UsesStock(item)) return true;
                if(v.Route=="luxury" && item.Tags!=null && item.Tags.Contains("LUXURY_ITEM")) return true;
                if(v.Route=="certificate" && item.Certificate) return true;
                if(v.Tier==0 && v.Route!="luxury" && v.Route!="certificate" && item.Id==v.Route) return true;
            }
            return false;
        }

        public static Layout Plan(List<Stock> stock,IEnumerable<string> ids,InvitationState state,
            int slots,int day,int appeal,bool intro,int width,int height,bool[,] cells=null,int normalSlots=int.MaxValue)
        {
            var requested=new HashSet<string>(ids);
            var selected=Visitor.All.Where(v=>requested.Contains(v.Id)).ToArray();
            var candidates=stock.Where(item=>RelevantTo(item,selected)).ToList();
            void Score(Layout layout)
            {
                layout.Coverage=layout.Matches=layout.Partial=layout.Gap=0;
                layout.Quality=0;
                foreach(var v in selected.Where(v=>v.Route!="black_lamp" && !state.Blocked.Contains(v.Id)))
                {
                    bool reached=v.Tier>0?layout.Buyers.Any(b=>v.Uses(b.Type) && b.Tier==v.Tier):
                        layout.Items.Any(s=>v.Route=="luxury"?s.Tags.Contains("LUXURY_ITEM"):
                            v.Route=="certificate"?s.Certificate:s.Id==v.Route);
                    if(reached)
                    {
                        layout.People.Add(v.Id);
                        if(v.Route=="scav_token") layout.Quality+=Math.Min(100,20*layout.Items.Count(s=>s.Id==v.Route));
                    }
                }
                var lamps=layout.Items.Where(s=>s.Id=="black_lamp").ToList();
                var targets=selected.Where(v=>v.Route=="black_lamp").ToArray();
                var counts=targets.ToDictionary(v=>v.Id,v=>0);
                while(lamps.Count>0 && targets.Length>0)
                {
                    // Prefer a new reachable invitation, then the largest chance gain, then a lamp already set.
                    var choice=(from v in targets
                        let n=counts[v.Id]
                        let gain=LampChance(v.Id,n+1,state.BlackMarket)-LampChance(v.Id,n,state.BlackMarket)
                        where gain>0 || LampChance(v.Id,lamps.Count+n,state.BlackMarket)>0
                        orderby n==0 descending,gain descending,lamps.Any(l=>l.LampTarget==v.Id) descending
                        select v).FirstOrDefault();
                    if(choice==null) break;
                    var lamp=lamps.FirstOrDefault(l=>l.LampTarget==choice.Id) ??
                        lamps.FirstOrDefault(l=>!counts.ContainsKey(l.LampTarget??"")) ?? lamps[0];
                    lamps.Remove(lamp);
                    counts[choice.Id]++;
                    if(lamp.LampTarget!=choice.Id) layout.LampChanges.Add((lamp,choice.Id));
                }
                foreach(var pair in counts)
                {
                    int chance=LampChance(pair.Key,pair.Value,state.BlackMarket);
                    if(chance>0) { layout.People.Add(pair.Key); layout.Quality+=chance; }
                }
                // Each merchandise slot can produce only one visitor. Shared repair/equipment
                // pools can have several slots when multiple goods categories rank.
                var reachedPeople=selected.Where(v=>layout.People.Contains(v.Id)).ToArray();
                layout.Coverage=reachedPeople.Where(v=>v.Tier>0).GroupBy(v=>(v.Route,v.Tier))
                    .Sum(group=>Math.Min(group.Count(),layout.Buyers.Count(b=>group.First().Uses(b.Type) && b.Tier==group.Key.Tier)));
                // Luxury shoppers come from the reputation perk. Every other display-triggered visitor
                // (gun orders, lamps, signs, tokens) is rolled in HandleNormalClient and uses a normal slot.
                layout.Coverage+=reachedPeople.Count(v=>v.Route=="luxury");
                int ordinary=reachedPeople.Where(v=>v.Tier==0 && v.Route!="luxury")
                    .Select(v=>v.Route=="black_lamp"?v.Id:v.Route).Distinct().Count();
                layout.Coverage+=Math.Min(ordinary,Math.Max(0,normalSlots));
                layout.Matches=layout.People.Count-Math.Max(0,ordinary-Math.Max(0,normalSlots));
                layout.Moves+=layout.LampChanges.Count;
            }
            return Planner.Search(candidates,slots,day,appeal,intro,Empty,Empty,width,height,cells,Score);
        }
    }
}
