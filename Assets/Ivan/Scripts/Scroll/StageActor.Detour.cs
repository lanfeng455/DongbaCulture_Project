using UnityEngine;
using Ivan.Diorama;
namespace Ivan.Scroll { public partial class StageActor {
    bool m_detouring,m_detourArc;
    Vector3 m_detourCentre,m_detourFootOffset;
    float m_detourRadius,m_detourAngle,m_detourSpeed;
    public bool IsCirclingPlayer => m_detouring;
    public float LastDetourMinimumClearance {get;private set;}
    public Vector3 LastDetourCentre => m_detourCentre;
    public Vector3 DetourFoot => transform.position+m_detourFootOffset;

    // Explicit staging action: ground-plane semicircle, never the local-X shortcut.
    public void MoveAroundPlayerLeft(){
        DioramaPlayerController player=null;
        foreach(var root in gameObject.scene.GetRootGameObjects()){
            player=root.GetComponentInChildren<DioramaPlayerController>();if(player!=null)break;
        }
        if(player==null)return;
        RestorePaperPose();StopMove();
        var foot=m_renderer!=null&&m_renderer.sprite!=null
            ? m_renderer.transform.TransformPoint(new Vector3(m_renderer.sprite.bounds.center.x,m_renderer.sprite.bounds.min.y,0))
            : transform.position;
        m_detourFootOffset=foot-transform.position;
        m_detourCentre=player.transform.position;m_detourCentre.y=foot.y;
        m_detourRadius=Mathf.Clamp((m_renderer==null?2:m_renderer.bounds.extents.x)+1f,3.2f,5f);
        m_detourSpeed=Mathf.Max(5.5f,m_cruiseSpeed);m_detourAngle=0;m_detourArc=false;m_detouring=true;
        LastDetourMinimumClearance=Vector2.Distance(new Vector2(foot.x,foot.z),new Vector2(m_detourCentre.x,m_detourCentre.z));
        // The authored fox is to the right. If replayed while already left, stay there.
        if(foot.x<=m_detourCentre.x-m_detourRadius*.8f){m_detouring=false;Face(1);}
    }
    bool UpdatePlayerDetour(){
        if(!m_detouring)return false;
        var before=DetourFoot;Vector3 foot;
        if(!m_detourArc){
            var entry=m_detourCentre+Vector3.right*m_detourRadius;
            foot=Vector3.MoveTowards(before,entry,m_detourSpeed*Time.deltaTime);
            if((foot-entry).sqrMagnitude<.00001f)m_detourArc=true;
        }else{
            m_detourAngle=Mathf.Min(Mathf.PI,m_detourAngle+m_detourSpeed/m_detourRadius*Time.deltaTime);
            foot=m_detourCentre+new Vector3(Mathf.Cos(m_detourAngle),0,-Mathf.Sin(m_detourAngle))*m_detourRadius;
            if(m_detourAngle>=Mathf.PI)m_detouring=false;
        }
        transform.position=foot-m_detourFootOffset;
        if(Mathf.Abs(foot.x-before.x)>.0001f)Face(foot.x-before.x);
        float distance=Vector2.Distance(new Vector2(foot.x,foot.z),new Vector2(m_detourCentre.x,m_detourCentre.z));
        LastDetourMinimumClearance=Mathf.Min(LastDetourMinimumClearance,distance);
        if(!m_detouring)Face(1); // Face Gaolequ after arriving on his left.
        return true;
    }
}}
