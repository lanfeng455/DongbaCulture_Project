using UnityEngine;
using UnityEngine.Rendering;

namespace DongbaPrototype {
    // One transparent quad per active MR actor. Parent to the rendered glyph
    // to inherit poses without adding any physics or input components.
    internal sealed class MRHeroMark {
        MeshRenderer mark;
        Material ink;
        public const string Label="Gaolequ vermilion seal";
        public void Sync(SpriteRenderer hero, float opacity, Camera eyes, bool table=false) {
            if (!eyes || !hero || !hero.sprite || !hero.enabled || hero.forceRenderingOff ||
                !hero.gameObject.activeInHierarchy || opacity * hero.color.a < .005f) {
                if (mark) mark.enabled=false;
                return;
            }
            if (!mark) {
                var go=new GameObject(Label, typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(hero.transform,false);
                go.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                mark=go.GetComponent<MeshRenderer>();
                mark.shadowCastingMode=ShadowCastingMode.Off;
                mark.receiveShadows=false;
                ink=new Material(Resources.Load<Shader>("MRHeroMark"));
                mark.sharedMaterial=ink;
                ink.SetFloat("_Table",table?1:0);
            }
            var sprite=hero.sprite;
            var b=sprite.bounds;
            float h=b.size.y;
            var center=b.center;
            if(hero.flipX)center.x=-center.x;
            if(hero.flipY)center.y=-center.y;
            // Approx. 1.9 degrees across at tabletop distance, capped for distant views.
            float distance=Vector3.Distance(eyes.transform.position,hero.bounds.center);
            float worldHeight=Mathf.Max(.001f,h*Mathf.Abs(hero.transform.lossyScale.y));
            float seal=Mathf.Clamp(distance*.11f/worldHeight,1,6);
            float width=Mathf.Max(b.size.x/h+.16f,.39f*seal);
            float height=1.15f+.41f*seal;
            float offset=height*.5f-.58f;
            mark.transform.localPosition=center+Vector3.up*(offset*h);
            mark.transform.localScale=new Vector3(width*h,height*h,1);
            ink.SetVector("_Panel",new Vector4(width,height,offset,seal));
            mark.gameObject.layer=hero.gameObject.layer;
            mark.sortingLayerID=hero.sortingLayerID;
            mark.sortingOrder=hero.sortingOrder-1;
            ink.mainTexture=sprite.texture;
            var r=sprite.rect;
            ink.SetVector("_Rect",new Vector4(r.x/sprite.texture.width,r.y/sprite.texture.height,r.width/sprite.texture.width,r.height/sprite.texture.height));
            ink.SetVector("_Shape",new Vector4(b.size.x/h,hero.flipX?-1:1,hero.flipY?-1:1,opacity*hero.color.a));
            mark.enabled=true;
        }
        public void Release(){
            if(mark)Object.Destroy(mark.gameObject);
            if(ink)Object.Destroy(ink);
        }
    }
}
