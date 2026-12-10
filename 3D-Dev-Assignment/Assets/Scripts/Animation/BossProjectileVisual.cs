using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BossProjectileVisual : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Texture2D orbTexture, trailTexture, impactTexture;
    [SerializeField] private float flightDuration = .8f;
    [SerializeField] private float arcHeight = 2f;
    [SerializeField] private float impactRadius = 2.5f;
    private Animator animator;
    private SpriteRenderer orb, impact;
    private TrailRenderer trail;
    private Coroutine flight;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (!target && GameObject.Find("Player")) target = GameObject.Find("Player").transform;
        orb = MakeSprite("ProjectileOrb", orbTexture, .35f);
        impact = MakeSprite("ProjectileImpact", impactTexture, impactRadius);
        impact.transform.localRotation = Quaternion.Euler(90,0,0);
        impact.gameObject.SetActive(false);
        trail = orb.gameObject.AddComponent<TrailRenderer>();
        trail.time = .22f; trail.startWidth = .3f; trail.endWidth = .02f;
        var shader = Shader.Find("Sprites/Default");
        if (shader && trailTexture) trail.material = new Material(shader) { mainTexture = trailTexture };
        trail.startColor = new Color(.8f,.1f,1f,.95f); trail.endColor = new Color(.8f,.1f,1f,0f);
        orb.gameObject.SetActive(false);
    }

    private SpriteRenderer MakeSprite(string name, Texture2D texture, float size)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(transform, false); go.transform.localScale = Vector3.one * size;
        var sr = go.GetComponent<SpriteRenderer>();
        if (texture) sr.sprite = Sprite.Create(texture, new Rect(0,0,texture.width,texture.height), Vector2.one*.5f, 100);
        sr.color = new Color(.8f,.15f,1f,1f);
        return sr;
    }

    public void Fire()
    {
        if (!target || !orb || !impact) return;
        if (flight != null) StopCoroutine(flight);
        flight = StartCoroutine(Travel(target.position));
    }

    private IEnumerator Travel(Vector3 destination)
    {
        var hand = animator ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
        Vector3 start = hand ? hand.position + hand.forward*.35f : transform.position + transform.up*5f;
        Vector3 ground = destination;
        var hits = Physics.RaycastAll(destination+Vector3.up*100f,Vector3.down,200f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        foreach(var hit in hits)
            if(!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(target) && hit.point.y>=ground.y) ground=hit.point;
        orb.gameObject.SetActive(true); trail.Clear();
        float elapsed=0;
        while(elapsed<flightDuration)
        {
            elapsed+=Time.deltaTime; float t=Mathf.Clamp01(elapsed/flightDuration);
            orb.transform.position=Vector3.Lerp(start,ground,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*arcHeight);
            yield return null;
        }
        orb.gameObject.SetActive(false);
        impact.transform.position=ground+Vector3.up*.06f; impact.transform.localScale=Vector3.one*impactRadius;
        impact.gameObject.SetActive(true); GetComponent<BossAnimationEventReceiver>()?.BossProjectileImpact(ground); yield return new WaitForSeconds(.5f);
        impact.gameObject.SetActive(false); flight=null;
    }
}