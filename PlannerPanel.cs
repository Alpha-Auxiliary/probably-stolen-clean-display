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

        void LateUpdate()
        {
            var manager=ClienteleUIManager.Instance;
            var current=manager==null ? null : manager.panel;
            if(current==null || !current.activeInHierarchy)
            {
                if(button!=null || section!=null) Detach();
                return;
            }
            if(owner==current && button!=null) return;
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
            caption.text="陈列规划";
            caption.alignment=TMPro.TextAlignmentOptions.Center;
            caption.raycastTarget=false;
            var inner=(RectTransform)label.transform;
            inner.anchorMin=Vector2.zero; inner.anchorMax=Vector2.one;
            inner.offsetMin=inner.offsetMax=Vector2.zero;
            var rect=(RectTransform)button.transform;
            float h=Mathf.Max(20,caption.fontSize*1.7f);
            rect.sizeDelta=new Vector2(Mathf.Max(76,caption.fontSize*5),h);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            PositionButton(panel,rect);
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
            factionFilter.text="买家阵营："+regions[region]+"  ›";
            categoryFilter.text="商品类别："+labels[category]+"  ›";
            result.text="点击筛选项可切换选项。选定后读取当前库存。";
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
            ActionRow(body,inline?"收起陈列规划":"返回顾客群体",CloseSection);
            factionFilter=ActionRow(body,"买家阵营",()=>{region=(region+1)%regions.Length; SetFilters();});
            categoryFilter=ActionRow(body,"商品类别",()=>{category=(category+1)%categories.Length; SetFilters();});
            ActionRow(body,"读取当前库存并计算",()=>{
                try { result.text=Plan(); } catch(Exception ex){ result.text="无法读取当前库存："+ex.Message; }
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
            if(width<=0 || height<=0 || width>64 || height>64) return "柜体格位尚未就绪。";
            var cells=new bool[width,height];
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
                cells[x,y]=shape.Get(shape.minX+x,shape.minY+y)==0;
            var stock=new List<Stock>();
            var known=new HashSet<GameItem>();
            void Read(GameGridInventory inventory,bool displayed)
            {
                if(inventory==null) return;
                foreach(var item in inventory.childItems)
                {
                    if(!known.Add(item)) continue;
                    var tags=item.GetGameItemType().ToArray();
                    var water=new List<string>();
                    if(item.IsTag("WATER"))
                    {
                        string id=WaterFeatureHelper.GetWaterFeature(item)?.fakeCondition?.identifier;
                        if(!string.IsNullOrEmpty(id)) water.Add(id);
                        if(tags.Contains("WATER_RATION") && (id==null || id.Length>0)) water.Add(WaterFeatureHelper.BASE_WATER_DISPLAY);
                    }
                    var size=item.modifiedShape;
                    stock.Add(new Stock{Name=item.identifierName+" ["+item.identifier+"] #"+(stock.Count+1),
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
            return (result.Matches>0?"命中目标的类别客位："+result.Matches:"搜索范围内未找到完全匹配。")+"\n"+result.Details+"\n"+
                (result.Moves==0?"保持当前陈列。":"移出："+string.Join("、",remove.Select(s=>s.Name))+"\n后仓取入："+string.Join("、",add.Select(s=>s.Name)))+
                (add.Count>0?"\n待验证候选：已检查格形边界与矩形排布，可能需要重排，物品放置条件需在游戏中确认。":"")+
                "\n按当前库存快照计算；搜索最多 5 次增删、1800 个候选。";
        }
    }
}