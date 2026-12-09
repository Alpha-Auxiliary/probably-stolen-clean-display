using System.Collections.Generic;
using UnityEngine;

namespace CleanDisplay
{
    sealed class ShowcaseItemAlerts
    {
        static readonly Color StolenColor=new Color(1f,.84f,.18f,1f);
        static readonly Color ContrabandColor=new Color(1f,.17f,.2f,1f);
        readonly Dictionary<GameItemElement,ShowcaseAlertOutline> outlines=new Dictionary<GameItemElement,ShowcaseAlertOutline>();
        readonly Dictionary<Sprite,SpriteOutline> contours=new Dictionary<Sprite,SpriteOutline>();
        readonly List<GameItemElement> expired=new List<GameItemElement>();
        float nextRefresh;

        internal void Refresh()
        {
            if(Time.unscaledTime<nextRefresh) return;
            // childItems returns a fresh list, so sample it a few times a second.
            nextRefresh=Time.unscaledTime+.15f;
            var entry=EmporiumEntry.Instance;
            var grid=entry==null?null:entry.showcaseElement;
            var gridRender=grid?.handler;
            if(gridRender==null || !gridRender.gameObject.activeInHierarchy)
            {
                Clear();
                return;
            }

            foreach(var pair in outlines)
            {
                var color=pair.Value!=null && pair.Key.parentInventory==grid && pair.Key.unitCount>0?AlertColor(pair.Key):null;
                if(!color.HasValue)
                    expired.Add(pair.Key);
                else if(pair.Value.color!=color.Value)
                    pair.Value.color=color.Value;
            }
            foreach(var item in expired)
            {
                RemoveOutline(outlines[item]);
                outlines.Remove(item);
            }
            expired.Clear();

            foreach(var stock in grid.childItems)
            {
                if(!(stock is GameItemElement item) || item.parentInventory!=grid || item.unitCount<=0 ||
                    outlines.ContainsKey(item) || item.rotator==null || item.background==null) continue;
                var color=AlertColor(item);
                if(!color.HasValue) continue;
                var source=item.background.image;
                if(source==null) continue;
                var border=new GameObject("CleanDisplay.ShowcaseOutline",typeof(RectTransform));
                var rect=(RectTransform)border.transform;
                rect.SetParent(source.rectTransform,false);
                rect.anchorMin=Vector2.zero;
                rect.anchorMax=Vector2.one;
                rect.pivot=source.rectTransform.pivot;
                rect.offsetMin=rect.offsetMax=Vector2.zero;
                var graphic=border.AddComponent<ShowcaseAlertOutline>();
                graphic.color=color.Value;
                graphic.raycastTarget=false;
                graphic.Bind(source,item.rotator.rectTransform,contours);
                outlines.Add(item,graphic);
            }
        }

        static Color? AlertColor(GameItem item)
        {
            if(ContrabandHelper.IsContraband(item)) return ContrabandColor;
            if(StolenHelper.IsStolenItem(item)) return StolenColor;
            return null;
        }

        internal void Clear()
        {
            foreach(var outline in outlines.Values) RemoveOutline(outline);
            outlines.Clear();
        }

        static void RemoveOutline(ShowcaseAlertOutline outline)
        {
            if(outline==null) return;
            outline.gameObject.SetActive(false);
            Object.Destroy(outline.gameObject);
        }
    }
}
