using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CleanDisplay
{
    public sealed class PlannerColumns : UnityEngine.UI.HorizontalOrVerticalLayoutGroup
    {
        public float textSize;
        bool Stacked=>Planner.StackColumns(rectTransform.rect.width,textSize);
        public override void CalculateLayoutInputHorizontal(){base.CalculateLayoutInputHorizontal(); CalcAlongAxis(0,Stacked);}
        public override void CalculateLayoutInputVertical()=>CalcAlongAxis(1,Stacked);
        public override void SetLayoutHorizontal()=>SetChildrenAlongAxis(0,Stacked);
        public override void SetLayoutVertical()=>SetChildrenAlongAxis(1,Stacked);
    }

    public sealed class PlannerPanel : MonoBehaviour
    {
        GameObject owner;
        readonly HashSet<string> selectedRegions=new HashSet<string>(), selectedCategories=new HashSet<string>();
        readonly string[] regions={"不限","上层","下层"};
        readonly string[] categories={"不限","FOOD","WATER","MEDICAL","HOUSEHOLD_GOOD","SUBSTANCE","MATERIAL","TOOL","MODULE","WEAPON","ARMOR","AMMUNITION"};
        readonly string[] labels={"不限","食物","水","医疗品","日用品","烟酒类","材料","工具","模组","武器","护甲","弹药"};

        string locale;
        string T(string chinese,string english)=>Planner.Chinese(locale)?chinese:english;
        string Faction(string id)=>id=="上层"?T("上层","Upper level"):id=="下层"?T("下层","Lower level"):T("不限","Any");
        readonly string[] english={"Any","Food","Water","Medical supplies","Household goods","Alcohol and tobacco","Materials","Tools","Modules","Weapons","Armor","Ammunition"};
        string Category(int index)=>index==0?Faction("不限"):Planner.DisplayName(TypeHelper.GetTypeDisplayName(categories[index]),categories[index],T(labels[index],english[index]));
        RectTransform section;
        TMPro.TextMeshProUGUI hostText,result;
        readonly List<Action> restore=new List<Action>();

        void LateUpdate()
        {
            var manager=ClienteleUIManager.Instance;
            var panel=manager==null?null:manager.panel;
            string code=panel!=null && panel.activeInHierarchy?LocHelper.GetCurrentLocaleCode():null;
            if(owner!=null && (panel!=owner || !owner.activeInHierarchy || code!=locale)) Detach();
            if(section!=null || panel==null || !panel.activeInHierarchy) return;
            if(manager.normalCustomerTitleTMP==null || manager.normalCustomerTMP==null || manager.merchandiseCustomerTMP==null) return;
            var root=panel.transform as RectTransform;
            if(root==null || root.rect.height<=0) return;
            owner=panel;
            locale=code;
            hostText=manager.normalCustomerTMP;
            Mount(root,manager);
        }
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
        static UnityEngine.UI.VerticalLayoutGroup Vertical(RectTransform parent)
        {
            var group=parent.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            group.childControlWidth=group.childControlHeight=true;
            group.childForceExpandHeight=false;
            group.spacing=3;
            return group;
        }

        static Bounds BoundsIn(RectTransform root,RectTransform rect)
        {
            var corners=new Vector3[4];
            rect.GetWorldCorners(corners);
            var bounds=new Bounds(root.InverseTransformPoint(corners[0]),Vector3.zero);
            foreach(var corner in corners) bounds.Encapsulate(root.InverseTransformPoint(corner));
            return bounds;
        }

        void Borrow(RectTransform rect,RectTransform parent)
        {
            var old=rect.parent; int index=rect.GetSiblingIndex();
            var min=rect.anchorMin; var max=rect.anchorMax; var pivot=rect.pivot;
            var size=rect.sizeDelta; var position=rect.anchoredPosition3D;
            restore.Add(()=>{
                if(rect==null || old==null) return;
                rect.SetParent(old,false);
                rect.SetSiblingIndex(index);
                rect.anchorMin=min; rect.anchorMax=max; rect.pivot=pivot;
                rect.sizeDelta=size; rect.anchoredPosition3D=position;
            });
            rect.SetParent(parent,false);
        }

        void Mount(RectTransform root,ClienteleUIManager manager)
        {
            var merch=manager.merchandiseCustomerTMP.rectTransform;
            var title=manager.normalCustomerTitleTMP.rectTransform;
            var normal=hostText.rectTransform;
            if(!merch.IsChildOf(root) || !normal.IsChildOf(root) || !title.IsChildOf(root)) return;
            var original=BoundsIn(root,merch);
            var heading=BoundsIn(root,title);
            var controls=root.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(x=>x is UnityEngine.UI.Selectable || x is UnityEngine.EventSystems.IPointerEnterHandler ||
                    x is UnityEngine.EventSystems.IPointerClickHandler)
                .Select(x=>x.transform as RectTransform).Where(x=>x!=null).Distinct().ToArray();
            var info=controls.Where(x=>!controls.Any(other=>other!=x && x.IsChildOf(other) && !title.IsChildOf(other)))
                .Where(x=>!x.IsChildOf(title) && !title.IsChildOf(x))
                .Where(x=>Mathf.Abs(BoundsIn(root,x).center.y-heading.center.y)<=Mathf.Max(3,Mathf.Min(heading.size.y,BoundsIn(root,x).size.y)*.55f))
                .ToArray();
            section=Child(root,"CleanDisplay.ClienteleContent");
            section.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout=true;
            Stretch(section);
            float inset=Mathf.Max(2,original.min.x-root.rect.xMin);
            section.offsetMin=new Vector2(inset,4);
            section.offsetMax=new Vector2(-inset,-Mathf.Max(0,root.rect.yMax-original.max.y));
            section.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            section.gameObject.AddComponent<UnityEngine.UI.Image>().color=Color.clear;
            var scroll=section.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.horizontal=false; scroll.scrollSensitivity=24;
            scroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;
            var body=Child(section,"Content");
            body.anchorMin=new Vector2(0,1); body.anchorMax=Vector2.one;
            body.pivot=new Vector2(.5f,1); body.sizeDelta=Vector2.zero;
            scroll.viewport=section; scroll.content=body;
            Vertical(body);
            body.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit=UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            Borrow(merch,body);
            var row=Child(body,"NormalCustomerHeading");
            var horizontal=row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            horizontal.childControlHeight=horizontal.childControlWidth=true;
            horizontal.childForceExpandWidth=false;
            Borrow(title,row);
            foreach(var icon in info)
            {
                var size=icon.rect.size;
                var slot=Child(row,"Info");
                var element=slot.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                element.preferredWidth=size.x; element.preferredHeight=size.y;
                Borrow(icon,slot); Stretch(icon);
            }
            Borrow(normal,body);
            Label(Child(body,"PlannerTitle"),T("陈列规划","Display plan"));
            var columns=Child(body,"Columns");
            var grid=columns.gameObject.AddComponent<PlannerColumns>();
            grid.textSize=hostText.fontSize;
            grid.childControlWidth=grid.childControlHeight=true;
            grid.childForceExpandHeight=false; grid.spacing=5;
            RectTransform Column(string name,float weight)
            {
                var column=Child(columns,name);
                var element=column.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                element.minWidth=0; element.preferredWidth=0; element.flexibleWidth=weight;
                Vertical(column);
                Label(Child(column,"Heading"),name);
                return column;
            }
            var factions=Column(T("买家阵营","Buyer faction"),1);
            var goods=Column(T("商品类别","Goods"),1.25f);
            var suggestions=Column(T("摆放建议","Suggestions"),2);
            foreach(var id in regions.Skip(1)) Checkbox(factions,selectedRegions,id,Faction(id));
            for(int i=1;i<categories.Length;i++) Checkbox(goods,selectedCategories,categories[i],Category(i));
            ActionRow(suggestions,T("查看建议","Check stock"),Refresh);
            result=Label(Child(suggestions,"Advice"),T("可多选。不勾选表示不限。","Select any options. Leave a group empty for any."));
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            scroll.verticalNormalizedPosition=1;
        }
        void Checkbox(RectTransform parent,HashSet<string> selected,string id,string name)
        {
            var rect=Child(parent,name);
            var background=rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color=new Color(.18f,.23f,.28f,1);
            var toggle=rect.gameObject.AddComponent<UnityEngine.UI.Toggle>();
            toggle.targetGraphic=background;
            var label=Label(Child(rect,"Label"),"");
            Stretch(label.rectTransform);
            label.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            var element=rect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            element.minHeight=Mathf.Max(24,hostText.fontSize*2.2f);
            toggle.isOn=selected.Contains(id);
            void Caption(bool on)=>label.text=(on?"[✓] ":"[  ] ")+name;
            Caption(toggle.isOn);
            toggle.onValueChanged.AddListener(on=>{
                if(on) selected.Add(id); else selected.Remove(id);
                Caption(on);
                if(result!=null) result.text=T("点“查看建议”按当前选择重新规划。","Check stock for your new selection.");
            });
        }
        void Refresh()
        {
            try { result.text=Plan(); }
            catch(Exception){result.text=T("暂时读不到库存，请稍后再试。","Try again once your stock is ready.");}
        }
        public void Detach()
        {
            for(int i=restore.Count-1;i>=0;i--) restore[i]();
            restore.Clear();
            if(section!=null){section.gameObject.SetActive(false); UnityEngine.Object.Destroy(section.gameObject);}
            section=null; result=null; owner=null;
        }

        void OnDestroy()=>Detach();
        static List<int[]> CabinetPositions(GameGridInventory grid,GameItem item,bool keep,int width,int height,List<GameItem> original)
        {
            var options=new List<int[]>();
            var seen=new HashSet<string>();
            var shape=item.modifiedShape;
            if(shape==null) return options;
            var cabinet=grid.inventoryShape;
            void Record(GridShape candidate)
            {
                int x=candidate.minX-cabinet.minX,y=candidate.minY-cabinet.minY;
                if(x<0 || y<0 || x+candidate.globalWidth>width || y+candidate.globalHeight>height) return;
                var points=new List<int>();
                for(int j=0;j<candidate.globalHeight;j++) for(int k=0;k<candidate.globalWidth;k++)
                    if(candidate.Intersects(candidate.minX+k,candidate.minY+j)) points.Add((y+j)*width+x+k);
                if(points.Count==0) return;
                string key=string.Join(",",points);
                if(seen.Contains(key)) return;
                if(!keep && !grid.CheckShapePlacement(item,candidate,original)) return;
                seen.Add(key);
                options.Add(points.ToArray());
            }
            if(keep) Record(shape);
            else
            {
                var candidate=new GridShapeBuilder(shape);
                for(int flip=0;flip<2;flip++) for(int turn=0;turn<4;turn++)
                {
                    candidate.SetTransform(0,0,flip!=0,turn);
                    for(int y=0;y+candidate.globalHeight<=height;y++)
                    for(int x=0;x+candidate.globalWidth<=width;x++)
                    {
                        candidate.SetTransform(cabinet.minX+x,cabinet.minY+y,flip!=0,turn);
                        Record(candidate);
                    }
                }
            }
            return options;
        }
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
            var original=grid.childItems.ToList();
            var machines=new Dictionary<GameItem,string>();
            var waters=new List<GameItem>();
            void Read(GameGridInventory inventory,bool displayed)
            {
                if(inventory==null) return;
                foreach(var item in inventory.childItems)
                {
                    if(item==null || !known.Add(item)) continue;
                    if(!displayed && (!GeneralHelper.IsItemEffectivelyOwned(item))) continue;
                    bool stolen=StolenHelper.IsStolenItem(item);
                    int restricted=PermitHelper.IsCoveredType(item,"FIREARM")?ContrabandHelper.GetRestrictedLevel(item):0;
                    bool covered=restricted>0 && PermitHelper.HavePermit("FIREARM",restricted);
                    if(Planner.Exclude(stolen,ContrabandHelper.IsContraband(item),restricted,covered))
                    {
                        if(displayed){
                            string name=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("这件商品","this item"));
                            if(item.MaxNumRemove()<=0){
                                var blocked=item.modifiedShape;
                                if(blocked==null) throw new InvalidOperationException();
                                for(int y=0;y<height;y++) for(int x=0;x<width;x++)
                                    if(blocked.Intersects(shape.minX+x,shape.minY+y)) cells[x,y]=false;
                                unsafeDisplay.Add(T("「"+name+"」暂时不能取下，它占的格子已扣除。",name+" cannot be removed. Its cells are reserved."));
                                continue;
                            }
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
                    string source=displayed?T("展示柜","the display case"):T("后舱","storage");
                    if(item.IsTag("LABELER_TAG") && GeneralHelper.IsItemEffectivelyOwned(item)) machines[item]=source;
                    if(!displayed && item.IsTag("TOOLBOX_TAG"))
                    {
                        string box=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("工具箱","toolbox"));
                        foreach(var tool in Planner.AccessibleTools(new[]{item},
                            toolItem=>GeneralHelper.IsItemEffectivelyOwned(toolItem) && !StolenHelper.IsStolenItem(toolItem) && !ContrabandHelper.IsContraband(toolItem),
                            toolItem=>toolItem.IsTag("TOOLBOX_TAG"),
                            toolItem=>ToolboxHelper.GetToolboxSlots(toolItem).Take(ToolboxHelper.GetUnlockedSlots(toolItem)).Select(slot=>slot.childItem),
                            toolItem=>toolItem.IsTag("LABELER_TAG")))
                            machines[tool]=T("后舱的「"+box+"」","the "+box+" in storage");
                    }
                    bool fixedInCase=item.MaxNumRemove()<=0;
                    if(!displayed && fixedInCase) continue;
                    if(displayed && (size==null || size.globalWidth<=0 || size.globalHeight<=0 || size.globalWidth>width || size.globalHeight>height))
                        throw new InvalidOperationException();
                    bool[,] mask=null;
                    if(size!=null && size.globalWidth>0 && size.globalWidth<=64 && size.globalHeight>0 && size.globalHeight<=64){
                        mask=new bool[size.globalWidth,size.globalHeight];
                        for(int y=0;y<size.globalHeight;y++) for(int x=0;x<size.globalWidth;x++)
                            mask[x,y]=size.Intersects(size.minX+x,size.minY+y);
                    }
                    stock.Add(new Stock{Name=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("未命名商品","unnamed item")),Footprint=mask,
                        Origin=source,FixedInCase=fixedInCase,Positions=new Lazy<List<int[]>>(()=>CabinetPositions(grid,item,displayed,width,height,original)),Tags=tags,WaterVotes=water.Select(w=>w==WaterFeatureHelper.PURE_WATER_DISPLAY?"pure":w==WaterFeatureHelper.HIGH_QUALITY_WATER_DISPLAY?"fine":w).ToArray(),
                        Rank=(int)item.GetNegociatedValue(),Value=(int)item.GetCurrentValue(false,true,true,false,0),
                        Width=size?.globalWidth??0,Height=size?.globalHeight??0,Displayed=displayed});
                }
            }
            Read(grid,true);Read(entry.backInvinvElement,false);
            var store=PlayerStore.Instance;
            var result=Planner.Search(stock,store.GetShowcaseTypeVisitorCount(),StoreStation.Instance.dayCounter,store.GetCurrentStoreAttractiveness(),!store.skipIntro,selectedRegions,selectedCategories,width,height,cells);
            var before=stock.Where(s=>s.Displayed).ToList();
            var add=result.Items.Except(before).ToList();
            var remove=before.Except(result.Items).ToList();
            var advice=new List<string>(unsafeDisplay);
            advice.AddRange(Planner.Moves(remove,false,Planner.Chinese(locale)));
            advice.AddRange(Planner.Moves(add,true,Planner.Chinese(locale)));
            if(result.Moves==0 && unsafeDisplay.Count==0) advice.Add(T("无需调整当前陈列。","Keep the current display."));
            int total=cells.Cast<bool>().Count(cell=>cell);
            int used=result.Items.Sum(item=>item.Area);
            advice.Add(T("按建议摆放后占用"+used+"格，还剩"+(total-used)+"格。","This arrangement uses "+used+" cells and leaves "+(total-used)+" free."));
            if(selectedCategories.Any(id=>!result.CoveredCategories.Contains(id)) && stock.Any(s=>!s.Displayed && s.Tags.Any(selectedCategories.Contains)) && !stock.Where(s=>!s.Displayed && s.Tags.Any(selectedCategories.Contains)).Any(s=>Planner.Fits(new List<Stock>{s},width,height,cells)))
                advice.Add(T("后舱有选中的商品，但柜里没有能放下它们的格位。","The selected goods in storage do not fit the available case layout."));
            if(result.Matches==0) advice.Add(T("这次没有找到能吸引目标买家的摆法。","No arrangement checked would attract your chosen buyers."));
            foreach(var id in regions.Where(id=>selectedRegions.Contains(id) && !result.CoveredRegions.Contains(id)))
                advice.Add(T("这套摆法还没吸引到"+Faction(id)+"买家。","This display does not yet attract "+Faction(id)+" buyers."));
            for(int i=1;i<categories.Length;i++)
                if(selectedCategories.Contains(categories[i]) && !result.CoveredCategories.Contains(categories[i]))
                    advice.Add(T("还没吸引到想买"+Category(i)+"的目标买家。","No matching buyer for "+Category(i)+" yet."));
            if(store.GetCurrentStoreAttractiveness()<100) advice.Add(T("先提高店铺吸引力，还差","Raise shop appeal by ")+(100-store.GetCurrentStoreAttractiveness())+T("点。"," points."));
            else if(!store.skipIntro && StoreStation.Instance.dayCounter==1) advice.Add(T("等序章第一天结束后再试。","Try again after the first day of the introduction."));
            else if(store.GetShowcaseTypeVisitorCount()==0) advice.Add(T("先增加展示柜的招客名额。","Unlock a showcase visitor slot first."));
            if(result.RankNeeded>0) advice.Add(T("增加这类商品的议价价值，还差约","Add goods of this kind worth about ")+result.RankNeeded+T("信用点才更有把握争到名额。"," more credits in negotiations to secure a slot."));
            if(selectedCategories.Count==1 && result.ValueNeeded>0) advice.Add(T("想吸引上层买家，这类货的陈列价值还差","To attract upper-level buyers, raise the displayed value of these goods by ")+result.ValueNeeded+T("信用点。"," credits."));
            if(result.DaysNeeded>0) advice.Add(T("等到第14天再试，上层买家届时才会考虑这类陈列。","Try again on day 14, when upper-level buyers can respond to this display."));
            if(selectedRegions.SetEquals(new[]{"上层"}) && selectedCategories.Overlaps(new[]{"MATERIAL","TOOL","MODULE"})) advice.Add(T("换一种商品。这类商品吸引的买家都来自下层。","Choose different goods. These goods attract lower-level buyers."));
            if(result.Tied) advice.Add(T("最后一个名额有几个类别并列，实际来客可能不同。","Several kinds of goods are tied for the last slot. The buyer may differ."));
            if(selectedCategories.Contains("WATER"))
            {
                var pair=(from water in waters from tool in machines where tool.Key.MayTarget(water) && tool.Key.CanTarget(water) select new {water,location=tool.Value}).FirstOrDefault();
                var target=pair?.water;
                string editableWater=target==null?null:Planner.DisplayName(target.GetDisplayName(true),target.identifier,T("这瓶水","this water"));
                if(machines.Count==0) advice.Add(T("展示柜和后仓里没找到你的标签机。暂时不能建议靠改标签招客。","No label maker was found among your goods in the case or storage."));
                else if(editableWater==null) advice.Add(T("没有找到现在能用标签机改贴“纯水”的水。","No water here can be relabeled as pure."));
                else advice.Add(T("取用"+pair.location+"里的标签机，查看「"+editableWater+"」。如果能贴上“纯水”，贴好后再查看摆放建议。标签会影响招客，水本身没变纯。","Use the label maker from "+pair.location+" on "+editableWater+". If it lets you choose Pure Water, apply the label and check the plan again. Buyers see the new label. The water itself stays the same."));
            }
            return string.Join("\n",advice);
        }
    }
}
