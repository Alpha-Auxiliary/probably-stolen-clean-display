using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CleanDisplay
{
    public sealed class PlannerPanel : MonoBehaviour
    {
        GameObject owner;
        GameObject button;
        int region, category;
        readonly string[] regions={"不限","上层","下层"};
        readonly string[] categories={"不限","FOOD","WATER","MEDICAL","HOUSEHOLD_GOOD","SUBSTANCE","MATERIAL","TOOL","MODULE","WEAPON","ARMOR","AMMUNITION"};
        readonly string[] labels={"不限","食物","水","医疗品","日用品","烟酒类","材料","工具","模组","武器","护甲","弹药"};

        string locale;
        string T(string chinese,string english)=>Planner.Chinese(locale)?chinese:english;
        string Faction(string id)=>id=="上层"?T("上层","Upper level"):id=="下层"?T("下层","Lower level"):T("不限","Any");
        readonly string[] english={"Any","Food","Water","Medical supplies","Household goods","Alcohol and tobacco","Materials","Tools","Modules","Weapons","Armor","Ammunition"};
        string Category(int index)=>index==0?Faction("不限"):Planner.DisplayName(TypeHelper.GetTypeDisplayName(categories[index]),categories[index],T(labels[index],english[index]));
        static readonly Dictionary<string,string> names=new Dictionary<string,string>{
            {"thirstySpacer","name_thirsty_spacer"},
            {"scavWaterShopper","name_scav"},
            {"waterSpace2","name_spacer"},
            {"waterStockpiler","name_water_stockpiler"},
            {"spacerFoodI","name_spacer"},
            {"hungrySpacer","name_hungry_spacer"},
            {"spacerChef","name_spacer_cook"},
            {"expeditionSupplier","name_expedition_supplier"},
            {"privateChef","name_upper_private_chef"},
            {"spacerMedical","name_injured_spacer"},
            {"sickChildCaretaker","name_sick_child_caretaker"},
            {"lowLevelDoctor","name_low_level_doctor"},
            {"clinicNurse","name_mid_level_nurse"},
            {"hospitalAdmin","name_upper_hospital_supplier"},
            {"lowerRepairman","name_lower_level_repairman"},
            {"scrap_byer","name_scrap_buyer"},
            {"maintenanceWorker","name_maintenance_worker"},
            {"lowerInventor","name_lower_level_inventor"},
            {"stationEngineer","name_station_engineer"},
            {"spacerHouseholdItem","name_spacer"},
            {"youngSpacerHousehold","name_young_spacer"},
            {"familyMother","name_lower_level_parent"},
            {"citizenHousehold","name_citizen"},
            {"upperMaid","name_upper_level_servant"},
            {"desperateAddict","name_desperate_addict"},
            {"wornOutSpacer","name_worn_out_spacer"},
            {"upperLevelHedonist","name_upper_level_hedonist"},
            {"scavenger","name_scavenger"},
            {"selfDefenseEnthusiast","name_self_defense_enthusiast"},
            {"privateSecurityContractor","name_private_security_contractor"},
        };
        string BuyerNames(string type,int tier)
        {
            var resolved=new List<string>();
            foreach(var raw in Planner.BuyerPool(type,tier).Split(new[]{" / "},StringSplitOptions.None))
            {
                var id=raw.Contains("clinicNurse")?"clinicNurse":raw;
                if(names.TryGetValue(id,out var key))
                {
                    var name=Planner.DisplayName(LocHelper.GetLocalizedClientName(key),key,null);
                    if(name!=null && !resolved.Contains(name)) resolved.Add(name);
                }
            }
            return string.Join(T("、",", "),resolved);
        }

        void LateUpdate()
        {
            var manager=ClienteleUIManager.Instance;
            var current=manager==null ? null : manager.panel;
            if(current==null || !current.activeInHierarchy)
            {
                if(button!=null || section!=null) Detach();
                return;
            }
            string selected=LocHelper.GetCurrentLocaleCode();
            if(owner==current && button!=null && selected==locale) return;
            bool reopen=owner==current && section!=null;
            locale=selected;
            Detach();
            var panel=current.transform as RectTransform;
            if(panel==null || manager.normalCustomerTitleTMP==null) return;
            owner=current;
            button=new GameObject("CleanDisplay.ClientelePlanner",typeof(RectTransform),
                typeof(UnityEngine.UI.LayoutElement),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button));
            button.transform.SetParent(panel,false);
            button.GetComponent<UnityEngine.UI.LayoutElement>().ignoreLayout=true;
            var face=button.GetComponent<UnityEngine.UI.Image>();
            face.color=new Color(.18f,.23f,.28f,1f);
            var control=button.GetComponent<UnityEngine.UI.Button>();
            control.targetGraphic=face;
            control.onClick.AddListener(TogglePlanner);
            var label=new GameObject("Label",typeof(RectTransform),typeof(TMPro.TextMeshProUGUI));
            label.transform.SetParent(button.transform,false);
            var caption=label.GetComponent<TMPro.TextMeshProUGUI>();
            caption.font=manager.normalCustomerTitleTMP.font;
            caption.fontSize=manager.normalCustomerTitleTMP.fontSize;
            caption.text=T("陈列规划","Plan display");
            caption.alignment=TMPro.TextAlignmentOptions.Center;
            caption.raycastTarget=false;
            var inner=(RectTransform)label.transform;
            inner.anchorMin=Vector2.zero; inner.anchorMax=Vector2.one;
            inner.offsetMin=inner.offsetMax=Vector2.zero;
            var rect=(RectTransform)button.transform;
            float h=Mathf.Max(20,caption.fontSize*1.7f);
            rect.sizeDelta=new Vector2(Mathf.Max(76,caption.fontSize*(Planner.Chinese(locale)?5:7)),h);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            PositionButton(panel,rect);
            if(reopen) TogglePlanner();
        }
        void PositionButton(RectTransform panel,RectTransform rect)
        {
            // Use free space inside the panel. Check existing text and controls in panel coordinates.
            var occupied=new List<Rect>();
            var corners=new Vector3[4];
            void Reserve(RectTransform target)
            {
                target.GetWorldCorners(corners);
                var bounds=new Bounds(panel.InverseTransformPoint(corners[0]),Vector3.zero);
                foreach(var corner in corners) bounds.Encapsulate(panel.InverseTransformPoint(corner));
                occupied.Add(Rect.MinMaxRect(bounds.min.x-2,bounds.min.y-2,bounds.max.x+2,bounds.max.y+2));
            }
            foreach(var text in panel.GetComponentsInChildren<TMPro.TMP_Text>())
                if(!text.transform.IsChildOf(rect)) Reserve(text.rectTransform);
            foreach(var control in panel.GetComponentsInChildren<UnityEngine.UI.Selectable>())
                if(!control.transform.IsChildOf(rect)) Reserve((RectTransform)control.transform);
            var area=panel.rect;
            for(float y=4;y+rect.rect.height<=area.height;y+=6)
            for(float x=area.width-rect.rect.width-4;x>=0;x-=6)
            {
                var spot=new Rect(area.xMin+x,area.yMax-y-rect.rect.height,rect.rect.width,rect.rect.height);
                if(occupied.Exists(other=>other.Overlaps(spot))) continue;
                rect.anchoredPosition=new Vector2(x,-y);
                return;
            }
            // A full panel has no safe interior slot. Place the tab immediately below its edge.
            rect.anchoredPosition=new Vector2(4,-area.height-2);
        }
        RectTransform section;
        TMPro.TextMeshProUGUI hostText, result, factionFilter, categoryFilter;
        bool inline;
        readonly List<TMPro.TextMeshProUGUI> hidden = new List<TMPro.TextMeshProUGUI>();
        readonly List<int> limits = new List<int>();

        RectTransform Child(Transform parent,string name)
        {
            var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            return rect;
        }
        static void Stretch(RectTransform rect)
        {
            rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        TMPro.TextMeshProUGUI Label(RectTransform rect,string value)
        {
            var label=rect.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            label.font=hostText.font;
            label.fontSize=hostText.fontSize;
            label.color=hostText.color;
            label.raycastTarget=false;
            label.richText=false;
            label.text=value;
            return label;
        }
        TMPro.TextMeshProUGUI ActionRow(RectTransform parent,string value,UnityEngine.Events.UnityAction action)
        {
            var rect=Child(parent,value);
            rect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight=Mathf.Max(24,hostText.fontSize*1.8f);
            var image=rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color=new Color(.18f,.23f,.28f,1f);
            var control=rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            control.targetGraphic=image;
            control.navigation=new UnityEngine.UI.Navigation {mode=UnityEngine.UI.Navigation.Mode.None};
            control.onClick.AddListener(action);
            var caption=Child(rect,"Label");
            Stretch(caption);
            var label=Label(caption,value);
            label.alignment=TMPro.TextAlignmentOptions.Center;
            return label;
        }
        void SetFilters()
        {
            factionFilter.text=T("买家阵营：","Buyer faction: ")+Faction(regions[region])+"  ›";
            categoryFilter.text=T("商品类别：","Goods: ")+Category(category)+"  ›";
            result.text=T("点选买家和商品，再查看摆放建议。","Choose a faction and goods, then check your stock.");
        }
        void TogglePlanner()
        {
            if(section!=null) { CloseSection(); return; }
            var manager=ClienteleUIManager.Instance;
            if(manager==null || manager.panel!=owner) return;
            hostText=manager.normalCustomerTMP;
            if(hostText==null || !hostText.transform.IsChildOf(owner.transform)) return;
            var scroll=hostText.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            if(scroll!=null && !scroll.transform.IsChildOf(owner.transform)) scroll=null;
            var content=scroll==null ? null : scroll.content;
            var group=content==null ? null : content.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            var fitter=content==null ? null : content.GetComponent<UnityEngine.UI.ContentSizeFitter>();
            inline=group!=null && group.isActiveAndEnabled && group.childControlHeight && fitter!=null &&
                fitter.isActiveAndEnabled && fitter.verticalFit==UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            RectTransform body;
            if(inline)
            {
                section=Child(content,"CleanDisplay.Inline");
                body=section;
            }
            else
            {
                // Use the native information viewport as an internal tab. Preserve its original scroll position.
                var viewport=scroll==null ? null : scroll.viewport;
                bool useViewport=viewport!=null && viewport!=content && content!=null && content.IsChildOf(viewport) &&
                    !viewport.GetComponentsInChildren<UnityEngine.UI.Selectable>().Any();
                RectTransform slot=useViewport ? viewport : hostText.rectTransform;
                section=Child(slot,"CleanDisplay.PlannerTab");
                section.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout=true;
                Stretch(section);
                section.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
                foreach(var label in slot.GetComponentsInChildren<TMPro.TextMeshProUGUI>())
                {
                    hidden.Add(label);
                    limits.Add(label.maxVisibleCharacters);
                    label.maxVisibleCharacters=0;
                }
                var surface=section.gameObject.AddComponent<UnityEngine.UI.Image>();
                surface.color=Color.clear;
                var scroller=section.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
                scroller.horizontal=false;
                scroller.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;
                scroller.scrollSensitivity=24;
                body=Child(section,"Content");
                body.anchorMin=new Vector2(0,1); body.anchorMax=Vector2.one;
                body.pivot=new Vector2(.5f,1); body.sizeDelta=Vector2.zero;
                body.anchoredPosition=Vector2.zero;
                scroller.viewport=section; scroller.content=body;
                body.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit=UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            }
            var layout=body.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.childControlWidth=layout.childControlHeight=true;
            layout.childForceExpandHeight=false; layout.spacing=3;
            layout.padding=new RectOffset(4,4,4,4);
            ActionRow(body,inline?T("收起陈列规划","Hide plan"):T("返回顾客群体","Back to clientele"),CloseSection);
            factionFilter=ActionRow(body,T("买家阵营","Buyer faction"),()=>{region=(region+1)%regions.Length; SetFilters();});
            categoryFilter=ActionRow(body,T("商品类别","Goods"),()=>{category=(category+1)%categories.Length; SetFilters();});
            ActionRow(body,T("查看摆放建议","Check my stock"),()=>{
                try { result.text=Plan(); } catch(Exception){ result.text=T("暂时读不到库存。请重新打开顾客群体再试。","Reopen the clientele panel and try again. Your stock could not be read."); }
            });
            result=Label(Child(body,"Result"),"");
            SetFilters();
            if(inline)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                scroll.verticalNormalizedPosition=0;
            }
        }
        void CloseSection()
        {
            if(section!=null)
            {
                section.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(section.gameObject);
                section=null;
            }
            for(int i=0;i<hidden.Count;i++)
                if(hidden[i]!=null) hidden[i].maxVisibleCharacters=limits[i];
            hidden.Clear(); limits.Clear();
        }

        public void Detach()
        {
            CloseSection();
            if(button!=null)
            {
                button.GetComponent<UnityEngine.UI.Button>().onClick.RemoveListener(TogglePlanner);
                button.SetActive(false);
                UnityEngine.Object.Destroy(button);
            }
            button=null;
            owner=null;
        }

        void OnDestroy()=>Detach();
        string Plan()
        {
            var entry=EmporiumEntry.Instance;
            var grid=entry.showcaseElement;
            var shape=grid.inventoryShape;
            int width=shape.globalWidth,height=shape.globalHeight;
            if(width<=0 || height<=0 || width>64 || height>64) return T("请稍后再试。展示柜还没准备好。","Try again once the display case is ready.");
            var cells=new bool[width,height];
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
                cells[x,y]=shape.Get(shape.minX+x,shape.minY+y)==0;
            var stock=new List<Stock>();
            var known=new HashSet<GameItem>();
            var unsafeDisplay=new List<string>();
            var machines=new List<GameItem>();
            var waters=new List<GameItem>();
            void Read(GameGridInventory inventory,bool displayed)
            {
                if(inventory==null) return;
                foreach(var item in inventory.childItems)
                {
                    if(!known.Add(item)) continue;
                    bool stolen=StolenHelper.IsStolenItem(item);
                    int restricted=PermitHelper.IsCoveredType(item,"FIREARM")?ContrabandHelper.GetRestrictedLevel(item):0;
                    bool covered=restricted>0 && PermitHelper.HavePermit("FIREARM",restricted);
                    if(Planner.Exclude(stolen,ContrabandHelper.IsContraband(item),restricted,covered))
                    {
                        if(displayed){
                            string name=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("这件商品","this item"));
                            unsafeDisplay.Add(stolen?T("请取下「"+name+"」。它还有赃物标记。","Remove "+name+" from the case. It is still marked as stolen."):
                                T("请取下「"+name+"」。目前无法确认可以合法展示，摆在柜里可能引来检查。","Remove "+name+" from the case. It may draw an inspection. Check its restrictions before displaying it."));
                        }
                        continue;
                    }
                    var tags=item.GetGameItemType().ToArray();
                    var water=new List<string>();
                    if(item.IsTag("WATER"))
                    {
                        var feature=WaterFeatureHelper.GetWaterFeature(item);
                        string id=feature?.fakeCondition?.identifier;
                        if(feature!=null && !feature.isDisabled && WaterHelper.GetTotalVolume(item)>0 && id!=WaterFeatureHelper.PURE_WATER_DISPLAY && GeneralHelper.IsItemOwned(item)
                            && LabelerHelper.IsEditableLabelFeature(feature) && ItemConditionList.conditionLookup[feature.category].Any(option=>option.identifier==WaterFeatureHelper.PURE_WATER_DISPLAY))
                            waters.Add(item);
                        if(!string.IsNullOrEmpty(id)) water.Add(id);
                        if(tags.Contains("WATER_RATION") && (id==null || id.Length>0)) water.Add(WaterFeatureHelper.BASE_WATER_DISPLAY);
                    }
                    var size=item.modifiedShape;
                    if(item.IsTag("LABELER_TAG") && GeneralHelper.IsItemOwned(item)) machines.Add(item);
                    bool[,] mask=null;
                    if(size!=null && size.globalWidth>0 && size.globalWidth<=64 && size.globalHeight>0 && size.globalHeight<=64){
                        mask=new bool[size.globalWidth,size.globalHeight];
                        for(int y=0;y<size.globalHeight;y++) for(int x=0;x<size.globalWidth;x++)
                            mask[x,y]=size.Intersects(size.minX+x,size.minY+y);
                    }
                    stock.Add(new Stock{Name=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("未命名商品","unnamed item")),Footprint=mask,
                        Origin=displayed?"展示柜":"后仓",Tags=tags,WaterVotes=water.Select(w=>w==WaterFeatureHelper.PURE_WATER_DISPLAY?"pure":w==WaterFeatureHelper.HIGH_QUALITY_WATER_DISPLAY?"fine":w).ToArray(),
                        Rank=(int)item.GetNegociatedValue(),Value=(int)item.GetCurrentValue(false,true,true,false,0),
                        Width=size?.globalWidth??0,Height=size?.globalHeight??0,Displayed=displayed});
                }
            }
            Read(grid,true);Read(entry.backInvinvElement,false);
            var store=PlayerStore.Instance;
            var result=Planner.Search(stock,store.GetShowcaseTypeVisitorCount(),StoreStation.Instance.dayCounter,store.GetCurrentStoreAttractiveness(),!store.skipIntro,regions[region],categories[category],width,height,cells);
            var before=stock.Where(s=>s.Displayed).ToList();
            var add=result.Items.Except(before).ToList();
            var remove=before.Except(result.Items).ToList();
            var advice=new List<string>(unsafeDisplay);
            if(remove.Count>0) advice.Add(T("从柜里取出：","Take out: ")+string.Join(T("、",", "),remove.Select(s=>s.Name)));
            if(add.Count>0) advice.Add(T("试着从后仓摆入：","Try displaying these from storage: ")+string.Join(T("、",", "),add.Select(s=>s.Name)));
            if(result.Moves==0 && unsafeDisplay.Count==0) advice.Add(T("先保持当前陈列。","Keep the current display."));
            if(add.Count>0) advice.Add(T("可能需要挪动柜里的货。请在展示柜里确认能摆下。","You may need to rearrange the case. Check that the goods fit before moving them."));
            if(result.Matches==0) advice.Add(T("这次没有找到能吸引目标买家的摆法。","No arrangement checked would attract your chosen buyers."));
            foreach(var buyer in result.Buyers)
            {
                string goods=Category(Array.IndexOf(categories,buyer.Type));
                string customers=BuyerNames(buyer.Type,buyer.Tier);
                advice.Add(T(goods+"可能吸引"+Faction(buyer.Faction)+"买家",goods+" may attract buyers from the "+Faction(buyer.Faction).ToLowerInvariant())+
                    (customers.Length>0?T("，例如"," such as ")+customers:"")+T("。","."));
            }
            if(store.GetCurrentStoreAttractiveness()<100) advice.Add(T("先提高店铺吸引力，还差","Raise shop appeal by ")+(100-store.GetCurrentStoreAttractiveness())+T("点。"," points."));
            else if(!store.skipIntro && StoreStation.Instance.dayCounter==1) advice.Add(T("等序章第一天结束后再试。","Try again after the first day of the introduction."));
            else if(store.GetShowcaseTypeVisitorCount()==0) advice.Add(T("先增加展示柜的招客名额。","Unlock a showcase visitor slot first."));
            if(result.RankNeeded>0) advice.Add(T("增加这类商品的议价价值，还差约","Add goods of this kind worth about ")+result.RankNeeded+T("信用点才更有把握争到名额。"," more credits in negotiations to secure a slot."));
            if(result.ValueNeeded>0) advice.Add(T("想吸引上层买家，这类货的陈列价值还差","To attract upper-level buyers, raise the displayed value of these goods by ")+result.ValueNeeded+T("信用点。"," credits."));
            if(result.DaysNeeded>0) advice.Add(T("等到第14天再试，上层买家届时才会考虑这类陈列。","Try again on day 14, when upper-level buyers can respond to this display."));
            if(region==1 && new[]{"MATERIAL","TOOL","MODULE"}.Contains(categories[category])) advice.Add(T("换一种商品。这类商品吸引的买家都来自下层。","Choose different goods. These goods attract lower-level buyers."));
            if(result.Tied) advice.Add(T("最后一个名额有几个类别并列，实际来客可能不同。","Several kinds of goods are tied for the last slot. The buyer may differ."));
            if(categories[category]=="WATER")
            {
                var target=waters.FirstOrDefault(water=>machines.Any(tool=>Planner.CanSuggestLabel(true,tool.MayTarget(water) && tool.CanTarget(water),true,true)));
                string editableWater=target==null?null:Planner.DisplayName(target.GetDisplayName(true),target.identifier,T("这瓶水","this water"));
                if(machines.Count==0) advice.Add(T("展示柜和后仓里没找到你的标签机。暂时不能建议靠改标签招客。","No label maker was found among your goods in the case or storage."));
                else if(editableWater==null) advice.Add(T("没有找到现在能用标签机改贴“纯水”的水。","No water here can be relabeled as pure."));
                else advice.Add(T("先用标签机查看「"+editableWater+"」。如果能贴上“纯水”，贴好后再查看摆放建议。标签会影响招客，水本身没变纯。","Check "+editableWater+" with the label maker. If it lets you choose Pure Water, apply the label and check the plan again. Buyers see the new label. The water itself stays the same."));
            }
            return string.Join("\n",advice);
        }
    }
}
