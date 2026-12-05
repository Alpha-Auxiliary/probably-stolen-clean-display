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
        TMPro.TextMeshProUGUI hostText,result,peopleHeading;
        string lastStockingLog;
        readonly Dictionary<string,UnityEngine.UI.Toggle> toggles=new Dictionary<string,UnityEngine.UI.Toggle>();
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
            peopleHeading=people.Find("Heading").GetComponent<TMPro.TextMeshProUGUI>();
            UpdateHeading();
            RectTransform ButtonGroup(string name)
            {
                var row=Child(suggestions,name);
                var layout=row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                layout.childControlWidth=layout.childControlHeight=true;
                layout.childForceExpandWidth=true; layout.childForceExpandHeight=false; layout.spacing=4;
                return row;
            }
            var planButtons=ButtonGroup("PlanButtons");
            ActionRow(planButtons,T("自动上架","Stock"),()=>Refresh(true));
            ActionRow(planButtons,T("查看建议","Preview"),()=>Refresh(false));
            var clearButtons=ButtonGroup("ClearButtons");
            ActionRow(clearButtons,T("清空选择","Clear selection"),ClearSelection);
            ActionRow(clearButtons,T("清空展柜","Empty display"),ClearShowcase);
            result=Label(Child(suggestions,"Advice"),T("勾选买家后，可以查看建议或自动上架。","Select buyers to preview suggestions or stock the display case."));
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
            toggles[id]=toggle;
            void Caption(bool on)=>label.text=(on?"[✓] ":"[  ] ")+name;
            Caption(toggle.isOn);
            toggle.onValueChanged.AddListener(on=>{
                if(on) selectedPeople.Add(id); else selectedPeople.Remove(id);
                Caption(on);
                changed();
                UpdateHeading();
                if(result!=null) result.text=T("买家选择已更新，可以查看建议或自动上架。","Selection updated. Preview suggestions or stock the display case.");
            });
        }
        void UpdateHeading()
        {
            if(peopleHeading==null) return;
            string title=T("想让谁来购物？","Who would you like to shop here?");
            peopleHeading.text=selectedPeople.Count==0?title:title+T("  已选 "+selectedPeople.Count+" 位","  ("+selectedPeople.Count+" selected)");
        }
        void ClearSelection()
        {
            foreach(var toggle in toggles.Values) if(toggle!=null && toggle.isOn) toggle.isOn=false;
            selectedPeople.Clear();
            UpdateHeading();
            if(result!=null) result.text=T("已清空选择。","Selection cleared.");
        }
        void ClearShowcase()
        {
            if(ItemMouseDragHandler.current!=null && ItemMouseDragHandler.current.IsDraggingItem)
            {
                result.text=T("请先放下正在拖动的物品。","Drop the item you are dragging first.");
                return;
            }
            try { lastStockingLog=ReturnDisplayItems(); }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                lastStockingLog=T("清空展柜失败，详情见游戏日志。","Could not empty the display. See the game log for details.");
            }
            result.text=lastStockingLog;
        }
        string ReturnDisplayItems()
        {
            var entry=EmporiumEntry.Instance;
            var display=entry?.showcaseElement;
            var storage=entry?.backInvinvElement;
            if(display==null || storage==null || !GeneralHelper.MayPlayerInsertInto(storage))
                return T("当前无法将展品退回后舱。","The display items cannot be returned to storage right now.");
            var items=display.childItems.Where(item=>item!=null).ToArray();
            if(items.Length==0) return T("展柜已经是空的。","The display is already empty.");

            var moves=items.Where(item=>!ShowcaseTransfers.IsPinnedForTransfer(item) && GeneralHelper.IsItemEffectivelyOwned(item) &&
                    item.modifiedShape!=null && item.unitCount>0 && item.MayRemove() && item.MaxNumRemove()>=item.unitCount)
                .OrderByDescending(item=>item.modifiedShape.globalWidth*item.modifiedShape.globalHeight)
                .Select(item=>new ShowcaseTransfers.Move(item,storage)).ToList();
            int moved=moves.Count, left=items.Length-moved;
            if(moved==0) return T("展柜里没有可搬动的物品。","There are no movable display items.");

            bool success=ShowcaseTransfers.TryApply(moves,out bool restored);
            try { ClienteleUIManager.Instance.RefreshUI(); }
            catch(Exception ex) { Debug.LogException(ex); }
            if(!success)
                return restored?T("清空展柜已取消。后舱放不下或游戏拒绝搬运，物品已恢复原位。",
                    "Emptying stopped. Storage was full or the game rejected a transfer. Items were restored."):
                    T("清空展柜已停止，部分物品未能恢复原位。请检查展柜、后舱和游戏日志。",
                    "Emptying stopped and some items could not be restored. Check the display, storage and game log.");
            return T("已退回后舱 "+moved+" 件。","Returned to storage: "+moved+".")+
                (left==0?"":T(" 另有 "+left+" 件固定或不可搬动的物品留在展柜。"," Left in the display (pinned or immovable): "+left+"."));
        }
        void Refresh(bool apply)
        {
            if(apply && ItemMouseDragHandler.current!=null && ItemMouseDragHandler.current.IsDraggingItem)
            {
                result.text=T("请先放下正在拖动的物品。","Drop the item you are dragging first.");
                return;
            }
            string message,stockingLog=null;
            try { message=Plan(apply,out stockingLog); }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                message=T("暂时无法完成陈列规划，详情见游戏日志。","Could not finish display planning. See the game log for details.");
            }
            if(apply) lastStockingLog=stockingLog??message;
            else if(lastStockingLog!=null) message=T("当前建议","Current suggestions")+"\n"+message+"\n\n"+
                T("上次搬运记录","Last transfer")+"\n"+lastStockingLog;
            result.text=message;
        }
        public void Detach()
        {
            for(int i=restore.Count-1;i>=0;i--) restore[i]();
            restore.Clear();
            if(section!=null){section.gameObject.SetActive(false); UnityEngine.Object.Destroy(section.gameObject);}
            toggles.Clear();
            section=null; result=null; peopleHeading=null; owner=null;
        }

        void OnDisable()=>Detach();
        static List<int[]> CabinetPositions(GameGridInventory grid,GameItem item,bool keep,int width,int height,
            List<GameItem> original,Dictionary<int[],GridShape> transforms)
        {
            var options=new List<int[]>();
            var seen=new HashSet<string>();
            if(!keep && !grid.MayHaveValidInventorySlot(item)) return options;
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
                var occupied=points.ToArray();
                options.Add(occupied);
                if(!keep && transforms!=null) transforms[occupied]=new GridShapeBuilder(candidate).Build();
            }
            if(keep) Record(shape);
            else foreach(var candidate in ShowcaseTransfers.CandidateShapes(shape,cabinet)) Record(candidate);
            return options;
        }
        string MoveList(IEnumerable<Stock> items)=>string.Join(T("、",", "),items.GroupBy(item=>item.Name)
            .Select(group=>group.Key+(group.Count()==1?"":" × "+group.Count())));

        string TierHint(Visitor v,int slots)
        {
            string rank=T("先让这类商品在展示柜的类别排名里进入前"+slots+"名。","First rank this category within the top "+slots+" in the display case. ");
            if(v.Tier==1) return rank+T("该类商品当前价值合计要低于145，店铺吸引力也要低于400，否则来的是更高档买家。","Keep its current value total under 145 and shop appeal under 400, or a higher-tier buyer comes instead.");
            if(v.Tier==2) return rank+T("该类商品当前价值合计要达到145（店铺吸引力达到400也行），同时不能达到高档条件。","Its current value total must reach 145 (or shop appeal 400) without meeting the top-tier condition.");
            return rank+T("该类商品当前价值合计要达到350（日用品300），并且已到第14天。","Its current value total must reach 350 (300 for household goods), and it must be day 14 or later.");
        }
        string Plan(bool apply,out string stockingLog)
        {
            stockingLog=null;
            var picked=Visitor.All.Where(v=>v.IsShoppingTarget && selectedPeople.Contains(v.Id)).ToArray();
            if(picked.Length==0) return T("请先勾选想招待的买家。","Select a buyer first.");
            var entry=EmporiumEntry.Instance;
            var grid=entry.showcaseElement;
            var storage=entry.backInvinvElement;
            if(apply && (storage==null || !GeneralHelper.MayPlayerInsertInto(grid)))
                return T("当前无法搬动展示柜和后舱里的物品。","The display case or storage is unavailable for transfers.");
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
            var transforms=apply?new Dictionary<int[],GridShape>():null;
            var gameItems=apply?new Dictionary<Stock,GameItem>():null;
            var machines=new Dictionary<GameItem,string>();
            var waters=new List<GameItem>();
            int reservedDisplayCells=0;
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
            void Read(IEnumerable<GameItem> items,bool displayed,string source)
            {
                foreach(var item in items)
                {
                    if(item==null || !known.Add(item)) continue;
                    if(Planner.IsOptionalDisplayItem(item.identifier) || ItemPinHelper.IsPinned(item))
                    {
                        if(displayed) reservedDisplayCells+=ReserveCells(item);
                        continue;
                    }
                    if(!displayed && !GeneralHelper.IsItemEffectivelyOwned(item)) continue;
                    if(displayed && ShowcaseTransfers.IsPinnedForTransfer(item))
                    {
                        reservedDisplayCells+=ReserveCells(item);
                        continue;
                    }
                    bool stolen=StolenHelper.IsStolenItem(item);
                    int restricted=PermitHelper.IsCoveredType(item,"FIREARM")?ContrabandHelper.GetRestrictedLevel(item):0;
                    bool covered=restricted>0 && PermitHelper.HavePermit("FIREARM",restricted);
                    if(Planner.Exclude(stolen,ContrabandHelper.IsContraband(item),restricted,covered))
                    {
                        if(displayed){
                            string name=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("这件商品","this item"));
                            if(apply || item.MaxNumRemove()<item.unitCount){
                                ReserveCells(item);
                                unsafeDisplay.Add(apply?T("自动上架会保留「"+name+"」的位置，请手动检查这件展品。","Automatic stocking left "+name+" in place. Check this item manually."):
                                    T("「"+name+"」暂时不能完整取下，它占的格子已扣除。",name+" cannot be removed in full. Its cells are reserved."));
                                continue;
                            }
                            unsafeDisplay.Add(stolen?T("请取下「"+name+"」。它还有赃物标记。","Remove "+name+" from the case. It is still marked as stolen."):
                                T("请取下「"+name+"」。目前无法确认可以合法展示，摆在柜里可能引来检查。","Remove "+name+" from the case. It may draw an inspection. Check its restrictions before displaying it."));
                        }
                        continue;
                    }
                    if(!displayed && (item.parentInventory==null || item.parentInventory.IsRemoveLocked())) continue;
                    if(!displayed && !LockHelper.IsCurrentlyLocked(item))
                    {
                        var contents=item.IsTag("TOOLBOX_TAG")
                            ?ToolboxHelper.GetToolboxSlots(item).Take(ToolboxHelper.GetUnlockedSlots(item)).Select(slot=>slot.childItem).Where(child=>child!=null).ToList()
                            :GraphUtils.FindChildrenType<GameItem>(item,child=>child.parentInventory is GameGridInventory,_=>false);
                        if(contents.Count>0)
                        {
                            string container=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("容器","container"));
                            Read(contents,false,T(source+"的「"+container+"」",container+" in "+source));
                            continue;
                        }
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
                    if(item.IsTag("LABELER_TAG") && GeneralHelper.IsItemEffectivelyOwned(item)) machines[item]=source;
                    bool fixedInCase=!item.MayRemove() || item.MaxNumRemove()<item.unitCount ||
                        (apply && !GeneralHelper.IsItemEffectivelyOwned(item));
                    if(!displayed && fixedInCase) continue;
                    if(displayed && (size==null || size.globalWidth<=0 || size.globalHeight<=0 || size.globalWidth>width || size.globalHeight>height))
                        throw new InvalidOperationException();
                    bool[,] mask=null;
                    if(size!=null && size.globalWidth>0 && size.globalWidth<=64 && size.globalHeight>0 && size.globalHeight<=64){
                        mask=new bool[size.globalWidth,size.globalHeight];
                        for(int y=0;y<size.globalHeight;y++) for(int x=0;x<size.globalWidth;x++)
                            mask[x,y]=size.Intersects(size.minX+x,size.minY+y);
                    }
                    var candidate=new Stock{Id=item.identifier,Name=Planner.DisplayName(item.GetDisplayName(true),item.identifier,T("未命名商品","unnamed item")),Footprint=mask,
                        Origin=source,FixedInCase=fixedInCase,Positions=new Lazy<List<int[]>>(()=>CabinetPositions(grid,item,displayed,width,height,original,transforms)),Tags=tags,WaterVotes=water.Select(w=>w==WaterFeatureHelper.PURE_WATER_DISPLAY?"pure":w==WaterFeatureHelper.HIGH_QUALITY_WATER_DISPLAY?"fine":w).ToArray(),
                        Rank=(int)item.GetNegociatedValue(),Value=(int)item.GetCurrentValue(false,true,true,false,0),
                        Width=size?.globalWidth??0,Height=size?.globalHeight??0,Displayed=displayed};
                    stock.Add(candidate);
                    if(gameItems!=null) gameItems.Add(candidate,item);
                }
            }
            Read(grid.childItems,true,T("展示柜","the display case"));
            if(storage!=null) Read(storage.childItems,false,T("后舱仓库","rear storage"));
            var counter=entry.backInvinvElementCounter;
            if(counter!=null) Read(counter.childItems,false,T("后舱台面","the rear counter"));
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
            if(!apply)
            {
                if(remove.Count>0) advice.Add(T("退回后舱：","Return to storage: ")+MoveList(remove));
                foreach(var source in add.GroupBy(item=>item.Origin))
                    advice.Add(T("从"+source.Key+"上架：","Stock from "+source.Key+": ")+MoveList(source));
            }
            if(result.Moves==0 && unsafeDisplay.Count==0 && result.Coverage>0) advice.Add(T("无需调整当前陈列。","Keep the current display."));
            int total=cells.Cast<bool>().Count(cell=>cell)+reservedDisplayCells;
            int used=result.Items.Sum(item=>item.Area)+reservedDisplayCells;
            advice.Add(T("剩余 "+(total-used)+" 格。",(total-used)+" cells free."));
            const int visibleBuyers=3;
            var possible=picked.Where(v=>result.People.Contains(v.Id)).ToArray();
            var missing=picked.Where(v=>!result.People.Contains(v.Id)).ToArray();
            string Estimate(Visitor v)
            {
                int chance=v.Tier>0?Planner.PickChance(v.PoolSize,result.Buyers.Count(b=>v.Uses(b.Type) && b.Tier==v.Tier)):
                    v.IsGunBuyer?ShowcaseHelper.GetGunBuyerChance(v.Route.Last()-'1'):
                    Math.Min(100,StoreReputationPerk.GetDiscerningTasteChance());
                return Person(v)+(chance>0?" ("+chance+"%)":"");
            }
            if(possible.Length>0)
            {
                string names=string.Join(T("、",", "),possible.Take(visibleBuyers).Select(Estimate));
                string more=possible.Length>visibleBuyers?T(" 等 "+possible.Length+" 位"," and "+(possible.Length-visibleBuyers)+" more"):"";
                advice.Add(T("可能来访：","Possible buyers: ")+names+more);
            }
            if(missing.Length>0)
            {
                advice.Add(T("未覆盖："+missing.Length+" 位。","Not covered: "+missing.Length+"."));
                var limits=new List<string>();
                if(missing.Any(v=>reasons.ContainsKey(v.Id) && v.IsGunBuyer && normalSlots<=0))
                    limits.Add(T("今天没有普通顾客名额","no normal customer slots"));
                if(missing.Any(v=>reasons.ContainsKey(v.Id) && v.IsGunBuyer && normalSlots>0))
                    limits.Add(T("部分枪械订购者当前不会来","some gun buyers are unavailable"));
                if(missing.Any(v=>reasons.ContainsKey(v.Id) && v.Route=="luxury"))
                    limits.Add(T("奢侈品买家条件未满足","luxury shopper requirements unmet"));
                if(missing.Any(v=>v.Route=="luxury") && !stock.Any(s=>s.Tags.Contains("LUXURY_ITEM")))
                    limits.Add(T("缺少可展示的奢侈品","no displayable luxury goods"));
                if(missing.Any(v=>v.IsGunBuyer && !stock.Any(s=>s.Id==v.Route)))
                    limits.Add(T("缺少对应枪械许可证","missing matching firearms permits"));
                if(missing.Any(v=>v.Tier>0))
                {
                    if(appeal<100) limits.Add(T("吸引力需到 100","shop appeal must reach 100"));
                    else if(!store.skipIntro && day==1 || merchandiseSlots==0) limits.Add(T("暂无商品买家名额","no merchandise buyer slots"));
                    else if(day<14 && missing.Any(v=>v.Tier==3)) limits.Add(T("高档买家第 14 天起出现","top-tier buyers start on day 14"));
                }
                if(limits.Count>0) advice.Add(T("限制：","Limits: ")+string.Join(T("、",", "),limits));
                else if(picked.Length==1 && missing[0].Tier>0) advice.Add(TierHint(missing[0],merchandiseSlots));
                else advice.Add(T("当前库存、档位或格位无法覆盖其余选择。","Current stock, buyer tiers or space limit the remaining selections."));
            }
            if(possible.Length>result.Coverage)
                advice.Add(T("部分买家共用名额，一次最多覆盖 "+result.Coverage+" 位。","Some buyers share slots. At most "+result.Coverage+" can visit per opening."));
            if(result.Tied) advice.Add(T("最后一个商品名额并列。","The last merchandise slot is tied."));
            if(picked.Any(v=>v.Id=="waterStockpiler" && !result.People.Contains(v.Id)) && day>=14)
            {
                var pair=(from water in waters from tool in machines where tool.Key.MayTarget(water) && tool.Key.CanTarget(water) select new {water,location=tool.Value}).FirstOrDefault();
                var target=pair?.water;
                string editableWater=target==null?null:Planner.DisplayName(target.GetDisplayName(true),target.identifier,T("这瓶水","this water"));
                if(editableWater!=null) advice.Add(T("可用"+pair.location+"的标签机给「"+editableWater+"」改贴纯水标签，再重新规划。",
                    "Relabel "+editableWater+" as Pure Water with the label maker in "+pair.location+", then recalculate."));
            }
            if(apply)
            {
                if(add.Count==0 && remove.Count==0)
                    stockingLog=T("自动上架：本次没有搬动物品。","Automatic stocking made no moves.");
                else
                {
                    var positions=new Dictionary<Stock,int[]>();
                    if(!Planner.Fits(result.Items,width,height,cells,positions))
                        return T("没有找到可执行的摆法，未搬动物品。","No executable placement was found. No items were moved.");
                    var moves=add.Select(item=>new ShowcaseTransfers.Move(gameItems[item],grid,transforms[positions[item]]))
                        .Concat(remove.OrderByDescending(item=>item.Area).Select(item=>new ShowcaseTransfers.Move(gameItems[item],storage))).ToList();
                    if(!ShowcaseTransfers.TryApply(moves,out bool restored))
                        return restored?T("自动上架停止：展示柜或后舱没有可用位置，或游戏拒绝了搬运。已恢复原位。",
                            "Stocking stopped because no legal transfer was available. Items were restored."):
                            T("自动上架停止，部分物品未能恢复原位。请检查展示柜、后舱和游戏日志。",
                            "Stocking stopped and some items could not be restored. Check the inventories and game log.");
                    var log=new List<string>{T("自动上架完成。","Stocking complete.")};
                    if(add.Count>0) log.Add(T("已上架：","Stocked: ")+MoveList(add));
                    if(remove.Count>0) log.Add(T("已退回后舱：","Returned to storage: ")+MoveList(remove));
                    stockingLog=string.Join("\n",log);
                    try { ClienteleUIManager.Instance.RefreshUI(); }
                    catch(Exception ex) { Debug.LogException(ex); }
                }
            }
            if(stockingLog!=null) advice.Insert(0,stockingLog);
            return string.Join("\n",advice);
        }
    }
}
