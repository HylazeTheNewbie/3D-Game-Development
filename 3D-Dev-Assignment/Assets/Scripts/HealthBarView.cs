using BloodyHell.Interface;
using TMPro;
using UnityEngine;
public sealed class HealthBarView : MonoBehaviour {
 [SerializeField] private RectTransform fillRect; [SerializeField] private MonoBehaviour sourceComponent; [SerializeField] private TMP_Text labelText; [SerializeField] private TMP_Text healthText;
 private IHealthDisplaySource source;
 public RectTransform FillRect=>fillRect;
 private void Awake(){if(fillRect==null){var fill=transform.Find("Fill");if(fill!=null)fillRect=fill as RectTransform;}}
 private void OnEnable(){if(sourceComponent!=null)BindSource(sourceComponent);}
 private void Start(){Refresh();}
 private void OnDisable(){Unsubscribe();}
 public bool BindSource(MonoBehaviour candidate){Unsubscribe();sourceComponent=candidate;source=candidate as IHealthDisplaySource;if(source==null)return false;source.OnHealthChanged+=HandleHealthChanged;Refresh();return true;}
 public void Unbind(){Unsubscribe();sourceComponent=null;}
 public void SetLabel(string label){if(labelText!=null)labelText.text=label??string.Empty;}
 private void Unsubscribe(){if(source!=null)source.OnHealthChanged-=HandleHealthChanged;source=null;}
 private void HandleHealthChanged(float current,float maximum){SetHealth(current,maximum);}
 private void Refresh(){if(source!=null)SetHealth(source.CurrentHealth,source.MaxHealth);}
 public void SetHealth(float current,float maximum){if(fillRect!=null){float ratio=maximum>0f?Mathf.Clamp01(current/maximum):0f;var parent=fillRect.parent as RectTransform;float width=parent==null?0f:parent.rect.width;float left=Mathf.Max(0f,fillRect.offsetMin.x);float right=Mathf.Max(0f,-fillRect.offsetMax.x);float emptyAnchor=width>0f?Mathf.Clamp01((left+right)/width):0f;var max=fillRect.anchorMax;max.x=Mathf.Lerp(emptyAnchor,1f,ratio);fillRect.anchorMax=max;}if(healthText!=null){int maxInt=Mathf.Max(0,Mathf.RoundToInt(maximum));int currentInt=Mathf.Clamp(Mathf.RoundToInt(current),0,maxInt);healthText.text=currentInt+" / "+maxInt;}}
}
