using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace CleanDisplay
{
    public sealed class ShowcaseAlertOutline : MaskableGraphic
    {
        Image source;
        RectTransform itemBounds;
        Dictionary<Sprite,SpriteOutline> cache;
        Sprite sprite;
        SpriteOutline contour;
        float thickness;

        internal void Bind(Image image,RectTransform bounds,Dictionary<Sprite,SpriteOutline> contours)
        {
            source=image;
            itemBounds=bounds;
            cache=contours;
            LateUpdate();
        }

        void LateUpdate()
        {
            if(source==null || itemBounds==null) return;
            var active=source.overrideSprite;
            if(active==null) active=source.sprite;
            var bounds=itemBounds.rect;
            float width=.5f*Mathf.Clamp(Mathf.Min(bounds.width,bounds.height)*.1f,1f,3f);
            if(active==sprite && Mathf.Approximately(width,thickness)) return;

            sprite=active;
            thickness=width;
            contour=null;
            if(sprite!=null && !cache.TryGetValue(sprite,out contour))
            {
                try { contour=SpriteOutline.Read(sprite); }
                catch(UnityException ex) { Debug.LogWarning("CleanDisplay could not read an item sprite: "+ex.Message); }
                cache.Add(sprite,contour);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(contour==null || source==null || sprite==null) return;

            var rect=source.GetPixelAdjustedRect();
            var size=sprite.rect.size;
            if(size.x<=0 || size.y<=0) return;
            if(source.preserveAspect && rect.width>0 && rect.height>0)
            {
                float scale=Mathf.Min(rect.width/size.x,rect.height/size.y);
                var fitted=size*scale;
                rect.position+=Vector2.Scale(rect.size-fitted,source.rectTransform.pivot);
                rect.size=fitted;
            }
            var pad=contour.Padding;
            var origin=rect.min+Vector2.Scale(rect.size,new Vector2(pad.x/size.x,pad.y/size.y));
            var span=Vector2.Scale(rect.size,new Vector2(1-(pad.x+pad.z)/size.x,1-(pad.y+pad.w)/size.y));
            float radius=thickness*.5f;
            foreach(var edge in contour.Edges)
            {
                var begin=origin+Vector2.Scale(edge.Start,span)-Vector2.one*radius;
                var end=origin+Vector2.Scale(edge.End,span)+Vector2.one*radius;
                int index=mesh.currentVertCount;
                mesh.AddVert(begin,color,Vector2.zero);
                mesh.AddVert(new Vector2(begin.x,end.y),color,Vector2.zero);
                mesh.AddVert(end,color,Vector2.zero);
                mesh.AddVert(new Vector2(end.x,begin.y),color,Vector2.zero);
                mesh.AddTriangle(index,index+1,index+2);
                mesh.AddTriangle(index,index+2,index+3);
            }
        }
    }

    sealed class SpriteOutline
    {
        internal readonly Vector4 Padding;
        internal readonly List<(Vector2 Start,Vector2 End)> Edges=new List<(Vector2,Vector2)>();

        SpriteOutline(Vector4 padding)=>Padding=padding;

        internal static SpriteOutline Read(Sprite sprite)
        {
            var splitAlpha=sprite.associatedAlphaSplitTexture;
            var texture=splitAlpha!=null?splitAlpha:sprite.texture;
            if(texture==null) return null;
            var outer=DataUtility.GetOuterUV(sprite);
            var offset=new Vector2(outer.x,outer.y);
            var scale=new Vector2(outer.z-outer.x,outer.w-outer.y);
            int sourceWidth=Mathf.RoundToInt(scale.x*texture.width);
            int sourceHeight=Mathf.RoundToInt(scale.y*texture.height);
            if(sourceWidth<=0 || sourceHeight<=0) return null;

            // Each exposed pixel side can use four vertices. Keep even a checkerboard below the UI mesh limit.
            const int maxSide=88;
            float sampleScale=Mathf.Min(1f,maxSide/(float)Mathf.Max(sourceWidth,sourceHeight));
            int width=Mathf.Max(1,Mathf.RoundToInt(sourceWidth*sampleScale));
            int height=Mathf.Max(1,Mathf.RoundToInt(sourceHeight*sampleScale));
            var opaque=ReadMask(texture,offset,scale,width,height,splitAlpha!=null);
            var outline=new SpriteOutline(DataUtility.GetPadding(sprite));
            bool Solid(int x,int y)=>x>=0 && x<width && y>=0 && y<height && opaque[y*width+x];
            Vector2 Point(int x,int y)=>new Vector2(x/(float)width,y/(float)height);
            for(int y=0;y<=height;y++)
            {
                int start=-1;
                for(int x=0;x<=width;x++)
                {
                    if(Solid(x,y)!=Solid(x,y-1)) { if(start<0) start=x; }
                    else if(start>=0) { outline.Edges.Add((Point(start,y),Point(x,y))); start=-1; }
                }
            }
            for(int x=0;x<=width;x++)
            {
                int start=-1;
                for(int y=0;y<=height;y++)
                {
                    if(Solid(x,y)!=Solid(x-1,y)) { if(start<0) start=y; }
                    else if(start>=0) { outline.Edges.Add((Point(x,start),Point(x,y))); start=-1; }
                }
            }
            return outline;
        }

        static bool[] ReadMask(Texture2D source,Vector2 offset,Vector2 scale,int width,int height,bool splitAlpha)
        {
            // Atlased textures can be GPU-only. Copy just this sprite's UV rectangle.
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            Texture2D readback=null;
            try
            {
                Graphics.Blit(source,target,scale,offset);
                RenderTexture.active=target;
                readback=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
                readback.ReadPixels(new Rect(0,0,width,height),0,0,false);
                var pixels=readback.GetPixels32();
                var mask=new bool[pixels.Length];
                for(int i=0;i<pixels.Length;i++) mask[i]=(splitAlpha?pixels[i].r:pixels[i].a)>=128;
                return mask;
            }
            finally
            {
                if(readback!=null) Object.Destroy(readback);
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
