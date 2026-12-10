using UnityEngine;

[DisallowMultipleComponent]
public sealed class BossAttackWarningVisuals : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Sprite warningSprite;
    [SerializeField] private Texture2D impactTexture;
    [SerializeField, Min(.1f)] private float impactRadius = 3f;
    [SerializeField] private float warningHeight = 2f;
    private Animator animator;
    private Transform warningMarker, impactMarker;
    private SpriteRenderer warningRenderer, impactRenderer;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (!target && GameObject.Find("Player")) target = GameObject.Find("Player").transform;
        CreateMarkers();
        HideWarning();
    }

    private void LateUpdate()
    {
        if (warningRenderer && warningRenderer.enabled)
        {
            var head = animator ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            warningMarker.position = (head ? head.position : transform.position + Vector3.up*8f) + Vector3.up*warningHeight;
            if(Camera.main) warningMarker.forward = warningMarker.position-Camera.main.transform.position;
        }
    }

    public void ShowWarning()
    {
        warningRenderer.enabled = warningSprite;
        if (!target || !impactRenderer || !impactTexture) return;
        var point=target.position; float groundY=point.y;
        var hits=Physics.RaycastAll(point+Vector3.up*100f,Vector3.down,200f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        foreach(var hit in hits)
            if(!hit.transform.IsChildOf(transform)&&!hit.transform.IsChildOf(target)&&hit.point.y>=groundY) groundY=hit.point.y;
        impactMarker.position=new Vector3(point.x,groundY+.08f,point.z);
        impactRenderer.enabled=true;
    }

    public void HideWarning()
    {
        if(warningRenderer) warningRenderer.enabled=false;
        if(impactRenderer) impactRenderer.enabled=false;
    }

    private void CreateMarkers()
    {
        var warn=new GameObject("BossWarning_Sprite"); warn.transform.SetParent(transform,false);
        warningMarker=warn.transform; warningRenderer=warn.AddComponent<SpriteRenderer>();
        warningRenderer.sprite=warningSprite; warningRenderer.sortingOrder=100;
        warningMarker.localScale=Vector3.one*.06f;

        var area=new GameObject("BossWarning_ImpactArea"); area.transform.SetParent(transform,false);
        impactMarker=area.transform; impactRenderer=area.AddComponent<SpriteRenderer>();
        if(impactTexture) impactRenderer.sprite=Sprite.Create(impactTexture,new Rect(0,0,impactTexture.width,impactTexture.height),new Vector2(.5f,.5f),100);
        impactRenderer.color=new Color(1f,.12f,.04f,.75f); impactRenderer.sortingOrder=99;
        impactMarker.localRotation=Quaternion.Euler(90,0,0); impactMarker.localScale=Vector3.one*impactRadius;
    }
}