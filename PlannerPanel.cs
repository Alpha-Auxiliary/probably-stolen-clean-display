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
        readonly HashSet<string> selectedPeople=new HashSet<string>();
        bool merchandiseExpanded,normalExpanded;
        readonly HashSet<string> expandedGroups=new HashSet<string>();
        string locale;
        string T(string chinese,string english)=>Planner.Chinese(locale)?chinese:english;
        string Person(Visitor visitor)
        {
            string note=T(visitor.ChineseNote,visitor.EnglishNote);
            string name=Planner.DisplayName(LocHelper.GetLocalizedClientName(visitor.NameKey),visitor.NameKey,"");
            return name.Length==0?note:name+" · "+note;
        }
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
        float HeadingSize=>hostText.fontSize*1.2f;
        TMPro.TextMeshProUGUI Label(RectTransform rect,string value,bool heading=false)
        {
            var label=rect.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            label.font=hostText.font;
            label.fontSize=heading?HeadingSize:hostText.fontSize;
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

        void Style(TMPro.TextMeshProUGUI text,float size)
        {
            float old=text.fontSize; bool auto=text.enableAutoSizing;
            restore.Add(()=>{
                if(text==null) return;
                text.enableAutoSizing=auto; text.fontSize=old;
            });
            text.enableAutoSizing=false; text.fontSize=size;
        }

        RectTransform Foldout(RectTransform parent,string caption,bool expanded,Action<bool> remember,bool sub,
            out TMPro.TextMeshProUGUI titleLabel,RectTransform title=null,RectTransform[] icons=null)
        {
            titleLabel=null;
            var foldout=Child(parent,"Foldout");
            Vertical(foldout);
            var row=Child(foldout,"Heading");
            var heading=row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            heading.childControlHeight=heading.childControlWidth=true;
            heading.childForceExpandWidth=false;
            var header=Child(row,"FoldoutButton");
            var layout=header.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.childControlWidth=layout.childControlHeight=true;
            layout.childForceExpandWidth=false;
            layout.padding=new RectOffset(6,6,3,3);
            var size=header.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            size.minHeight=Mathf.Max(24,hostText.fontSize*1.8f);
            size.flexibleWidth=1;
            var background=header.gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color=new Color(.18f,.23f,.28f,1f);
            var button=header.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic=background;
            var arrow=Label(Child(header,"Arrow"),"");
            arrow.alignment=TMPro.TextAlignmentOptions.Center;
            arrow.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth=hostText.fontSize*1.5f;
            if(title==null)
            {
                titleLabel=Label(Child(header,"Title"),caption,!sub);
                titleLabel.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            }
            else Borrow(title,header);
            if(icons!=null)
            {
                foreach(var icon in icons)
                {
                    var iconSize=icon.rect.size;
                    var slot=Child(row,"Info");
                    var element=slot.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                    element.preferredWidth=iconSize.x; element.preferredHeight=iconSize.y;
                    Borrow(icon,slot); Stretch(icon);
                }
            }

            var content=Child(foldout,"Content");
            var contentLayout=Vertical(content);
            if(sub) contentLayout.padding=new RectOffset(14,0,0,0);
            void Apply()
            {
                arrow.text=expanded?"▼":"▶";
                content.gameObject.SetActive(expanded);
            }
            button.onClick.AddListener(()=>{
                expanded=!expanded;
                remember(expanded);
                Apply();
            });
            Apply();
            return content;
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
            var merchandiseContent=Foldout(body,T("展示商品吸引的预期买家","Expected buyers attracted by displayed merchandise"),
                merchandiseExpanded,expanded=>merchandiseExpanded=expanded,false,out _);
            Borrow(merch,merchandiseContent);
            var normalContent=Foldout(body,null,normalExpanded,expanded=>normalExpanded=expanded,false,out _,title,info);
            Borrow(normal,normalContent);
            Style(manager.merchandiseCustomerTMP,hostText.fontSize);
            Style(hostText,hostText.fontSize);
            Style(manager.normalCustomerTitleTMP,HeadingSize);
            Label(Child(body,"PlannerTitle"),T("陈列规划","Display plan"),true);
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
                Label(Child(column,"Heading"),name,true);
                return column;
            }
            var people=Column(T("想让谁来购物？","Who would you like to shop here?"),2);
            var suggestions=Column(T("摆放建议","Suggestions"),2);
            foreach(var group in Visitor.All.Where(v=>v.IsShoppingTarget).GroupBy(v=>v.IsGunBuyer?"permit_gun":v.Route))
            {
                var members=group.ToArray();
                string key=group.Key;
                string name=T(members[0].ChineseNote,members[0].EnglishNote);
                TMPro.TextMeshProUGUI caption=null;
                string Title()
                {
                    int count=members.Count(v=>selectedPeople.Contains(v.Id));
                    return count==0?name:name+" ("+count+")";
                }
                var content=Foldout(people,name,expandedGroups.Contains(key),expanded=>{
                    if(expanded) expandedGroups.Add(key); else expandedGroups.Remove(key);
                },true,out caption);
                foreach(var visitor in members)
                    Checkbox(content,visitor.Id,Person(visitor),()=>caption.text=Title());
                caption.text=Title();
            }
            ActionRow(suggestions,T("查看建议","Check stock"),Refresh);
            result=Label(Child(suggestions,"Advice"),T("勾选想招待的买家，再点“查看建议”按库存规划陈列。","Select the buyers you want, then check stock to plan your display."));
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            scroll.verticalNormalizedPosition=1;
        }
        void Checkbox(RectTransform parent,string id,string name,Action changed)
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
            toggle.isOn=selectedPeople.Contains(id);
            void Caption(bool on)=>label.text=(on?"[✓] ":"[  ] ")+name;
            Caption(toggle.isOn);
            toggle.onValueChanged.AddListener(on=>{
                if(on) selectedPeople.Add(id); else selectedPeople.Remove(id);
                Caption(on);
                changed();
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

        void OnDisable()=>Detach();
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
        string TierHint(Visitor v,int slots)
        {
            string rank=T("先让这类商品在展示柜的类别排名里进入前"+slots+"名。","First rank this category within the top "+slots+" in the display case. ");
            if(v.Tier==1) return rank+T("该类商品当前价值合计要低于145，店铺吸引力也要低于400，否则来的是更高档买家。","Keep its current value total under 145 and shop appeal under 400, or a higher-tier buyer comes instead.");
            if(v.Tier==2) return rank+T("该类商品当前价值合计要达到145（店铺吸引力达到400也行），同时不能达到高档条件。","Its current value total must reach 145 (or shop appeal 400) without meeting the top-tier condition.");
            return rank+T("该类商品当前价值合计要达到350（日用品300），并且已到第14天。","Its current value total must reach 350 (300 for household goods), and it must be day 14 or later.");
        }
        string Plan()
        {
            var picked=Visitor.All.Where(v=>v.IsShoppingTarget && selectedPeople.Contains(v.Id)).ToArray();
            if(picked.Length==0) return T("请先勾选想招待的买家。","Select a buyer first.");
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
            int optionalCells=0;
            int ReserveCells(GameItem item)
            {
                var blocked=item.modifiedShape;
                if(blocked==null) throw new InvalidOperationException();
                int count=0;
                for(int y=0;y<height;y++) for(int x=0;x<width;x++)
                {
                    if(!cells[x,y] || !blocked.Intersects(shape.minX+x,shape.minY+y)) continue;
                    cells[x,y]=false;
                    count++;
                }
                return count;
            }
            void Read(GameGridInventory inventory,bool displayed)
            {
                if(inventory==null) return;
                foreach(var item in inventory.childItems)
                {
                    if(item==null || !known.Add(item)) continue;
                    if(Planner.IsOptionalDisplayItem(item.identifier))
                    {
                        if(displayed) optionalCells+=ReserveCells(item);
                        continue;
                    }
                    if(!displayed && (!GeneralHelper.IsItemEffectivelyOwned(item))) continue;
                    bool stolen=StolenHelper.IsStolenItem(item);
                    int restricted=PermitHelper.IsCoveredType(item,"FIREARM")?ContrabandHelper.GetRestrictedLevel(item):0;
                    bool covered=restricted>0 && PermitHelper.HavePermit("FIREARM",restricted);
                    if(Planner.Exclude(stolen,ContrabandHelper.IsContraband(item),restricted,covered))
                    {
                        if(displayed){
                            string name=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("这件商品","this item"));
                            if(item.MaxNumRemove()<=0){
                                ReserveCells(item);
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
                    stock.Add(new Stock{Id=item.identifier,Name=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("未命名商品","unnamed item")),Footprint=mask,
                        Origin=source,FixedInCase=fixedInCase,Positions=new Lazy<List<int[]>>(()=>CabinetPositions(grid,item,displayed,width,height,original)),Tags=tags,WaterVotes=water.Select(w=>w==WaterFeatureHelper.PURE_WATER_DISPLAY?"pure":w==WaterFeatureHelper.HIGH_QUALITY_WATER_DISPLAY?"fine":w).ToArray(),
                        Rank=(int)item.GetNegociatedValue(),Value=(int)item.GetCurrentValue(false,true,true,false,0),
                        Width=size?.globalWidth??0,Height=size?.globalHeight??0,Displayed=displayed});
                }
            }
            Read(grid,true);Read(entry.backInvinvElement,false);
            var store=PlayerStore.Instance;
            int day=StoreStation.Instance.dayCounter;
            var state=new InvitationState();
            var reasons=new Dictionary<string,string>();
            void Block(Visitor visitor,string reason){state.Blocked.Add(visitor.Id);reasons[visitor.Id]=reason;}
            int normalSlots=store.storeClientManager.GetNormalCustomerCount();
            int appeal=store.GetCurrentStoreAttractiveness();
            int merchandiseSlots=store.GetShowcaseTypeVisitorCount();
            foreach(var v in picked)
            {
                if(v.Route=="luxury" && (!StoreReputation.IsPerkUnlocked("UL_DISCERNING_TASTE") || !store.skipIntro && day<14 ||
                    ShowcaseHelper.GetDiscerningShopperCooldownLeft()>1 || StoreReputationPerk.GetDiscerningTasteChance()<=0))
                    Block(v,T("先解锁挑选奢侈品的声望特长，并等到可以再次招待这位客人。","Unlock the luxury shopping perk and wait until this visitor is available."));
                if(v.IsGunBuyer && ShowcaseHelper.GetGunBuyerChance(v.Route.Last()-'1')<=0)
                    Block(v,T("目前即使展示对应的枪械许可证，这位买家也不会来订购。","This buyer cannot place an order even if the matching firearms permit is displayed."));
                else if(v.IsGunBuyer && normalSlots<=0)
                    Block(v,T("今天没有普通顾客名额。枪械订购者要占用普通顾客名额。","There is no normal customer slot today. Gun orders use one."));
            }
            var result=VisitorPlanner.Plan(stock,picked.Select(v=>v.Id),state,merchandiseSlots,day,
                appeal,!store.skipIntro,width,height,cells,normalSlots);
            var before=stock.Where(s=>s.Displayed).ToList();
            var add=result.Items.Except(before).ToList();
            var remove=before.Except(result.Items).ToList();
            var advice=new List<string>(unsafeDisplay);
            advice.AddRange(Planner.Moves(remove,false,Planner.Chinese(locale)));
            advice.AddRange(Planner.Moves(add,true,Planner.Chinese(locale)));
            if(result.Moves==0 && unsafeDisplay.Count==0 && result.Coverage>0) advice.Add(T("无需调整当前陈列。","Keep the current display."));
            int total=cells.Cast<bool>().Count(cell=>cell)+optionalCells;
            int used=result.Items.Sum(item=>item.Area)+optionalCells;
            advice.Add(T("按建议摆放后占用"+used+"格，还剩"+(total-used)+"格。","This arrangement uses "+used+" cells and leaves "+(total-used)+" free."));
            foreach(var v in picked)
            {
                string who=Person(v);
                if(result.People.Contains(v.Id))
                {
                    int chance=v.Tier>0?Planner.PickChance(v.PoolSize,result.Buyers.Count(b=>v.Uses(b.Type) && b.Tier==v.Tier)):
                        v.IsGunBuyer?ShowcaseHelper.GetGunBuyerChance(v.Route.Last()-'1'):
                        v.Route=="luxury"?Math.Min(100,StoreReputationPerk.GetDiscerningTasteChance()):0;
                    advice.Add(chance>0?T("可能来访："+who+"，本次开门约"+chance+"%。","Possible visitor: "+who+", about "+chance+"% this opening."):
                        T("可能来访："+who+"。","Possible visitor: "+who+"."));
                }
                else if(reasons.TryGetValue(v.Id,out var reason)) advice.Add(who+" — "+reason);
                else if(v.Route=="luxury" && !stock.Any(s=>s.Tags.Contains("LUXURY_ITEM")))
                    advice.Add(who+" — "+T("先准备一件可以安全展示的奢侈品。","Find a luxury item you can safely display."));
                else if(v.IsGunBuyer && !stock.Any(s=>s.Id==v.Route))
                    advice.Add(who+" — "+T("先准备对应的枪械许可证。","Get the matching firearms permit first."));
                else if(v.Tier>0) advice.Add(who+" — "+TierHint(v,merchandiseSlots));
                else advice.Add(who+" — "+T("用当前库存和格位，暂未找到能兼顾此人的摆法。","No arrangement found for this person with the current stock and space."));
            }
            if(picked.Count(v=>v.IsGunBuyer && result.People.Contains(v.Id))>Math.Max(0,normalSlots))
                advice.Add(T("今天只有"+Math.Max(0,normalSlots)+"个普通顾客名额，枪械订购者按顺序掷骰，名额用完后面的就不会来。","Only "+Math.Max(0,normalSlots)+" normal customer slot(s) today. Gun orders roll in order and later ones are skipped once the slots are used."));
            if(result.People.Count>result.Coverage)
                advice.Add(T("这些人共用部分名额，一次开门最多能兼顾其中"+result.Coverage+"位。","Some visitors share a slot. At most "+result.Coverage+" of these people can respond together."));
            if(picked.Any(v=>v.Tier>0 && !result.People.Contains(v.Id)))
            {
                if(store.GetCurrentStoreAttractiveness()<100) advice.Add(T("先把店铺吸引力提高到100。","Raise shop appeal to 100 first."));
                else if(!store.skipIntro && day==1 || store.GetShowcaseTypeVisitorCount()==0)
                    advice.Add(T("当前没有商品展示来客名额。","No merchandise visitor slot is available right now."));
                else if(day<14 && picked.Any(v=>v.Tier==3)) advice.Add(T("高档商品买家从第14天起才可能来访。","Top-tier merchandise buyers can visit from day 14."));
            }
            if(result.Tied) advice.Add(T("几类商品争最后一个名额，实际来客可能不同。","Several goods tie for the last slot, so the visitor may differ."));
            if(picked.Any(v=>v.Id=="waterStockpiler" && !result.People.Contains(v.Id)) && day>=14)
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
