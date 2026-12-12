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
    private bool followTarget;
    private float activeRadius;
    private readonly RaycastHit[] groundHits = new RaycastHit[24];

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

        if (impactRenderer && impactRenderer.enabled && followTarget && target)
            PlaceImpactMarker(target.position);
    }

    public void ShowWarning(float radius, bool followPlayer)
    {
        HideWarning();
        followTarget = followPlayer;
        activeRadius = Mathf.Max(.1f, radius);
        if (warningRenderer) warningRenderer.enabled = warningSprite;
        if (!impactRenderer || !impactTexture || (followPlayer && !target)) return;
        PlaceImpactMarker(followPlayer ? target.position : transform.position);
        impactRenderer.enabled = true;
    }

    public void ShowSignalOnly()
    {
        HideWarning();
        if (warningRenderer) warningRenderer.enabled = warningSprite;
    }

    private void PlaceImpactMarker(Vector3 point)
    {
        float groundY=point.y;
        int hitCount=Physics.RaycastNonAlloc(point+Vector3.up*100f,Vector3.down,groundHits,200f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<hitCount;i++)
        {
            var hit=groundHits[i];
            if(!hit.transform.IsChildOf(transform)&&(!target||!hit.transform.IsChildOf(target))&&hit.point.y>=groundY) groundY=hit.point.y;
        }
        impactMarker.position=new Vector3(point.x,groundY+.08f,point.z);
        impactMarker.localScale=Vector3.one*activeRadius;
    }

    public void HideWarning()
    {
        followTarget = false;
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
