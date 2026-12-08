using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonNextDialog : BaseButton, IPointerEnterHandler
{
    private DialogueGraphRunner dialogRunner;
    protected override void Start()
    {
        base.Start();
        this.dialogRunner = FindFirstObjectByType<DialogueGraphRunner>();
    }
    protected override void OnClick()
    {
        base.OnClick();
        this.dialogRunner.AdvanceNext();
    }
    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        transform.DOKill();
        transform.localPosition = this.originalPos;
        transform.DOShakePosition(0.3f, 10f, 20, 90, false, true).SetUpdate(true);
    }
}
