using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InfoWeaponControll : MonoBehaviour
{
    private Camera mainCamera;
    [SerializeField] private RectTransform reactUI;

    [SerializeField] private Vector3 worldOffset;
    [Range(0f, 1f)] [SerializeField] private float screenPadding ;
    private Vector3[] _corners = new Vector3[4];
    private InfoWeaponView infoWeaponView;
    private void Awake()
    {
        this.infoWeaponView = GetComponentInChildren<InfoWeaponView>();
        this.mainCamera = Camera.main;
        EventManager.Instance.Subscribe<WeaponItem, Transform>(NameEvent.Event_ShowInfoWeapon, ShowView);
        EventManager.Instance.Subscribe(NameEvent.Event_HideInfoWeapon, HideView);
    }
    void Start()
    {
        HideView();
    }
    public void ShowView(WeaponItem item, Transform weaaponTransform)
    {
        this.infoWeaponView.Show(item);
        UpdateUIPosition(weaaponTransform);
    }
    public void HideView()
    {
        this.infoWeaponView.Hide();
    }
    private void UpdateUIPosition(Transform weaaponTransform)
    {
        Vector3 desiredWorldPos = weaaponTransform.position + worldOffset;
        Vector3 viewportPos = this.mainCamera.WorldToViewportPoint(desiredWorldPos);

        this.reactUI.GetWorldCorners(_corners);
        Vector3 bottomLeftVP = this.mainCamera.WorldToViewportPoint(_corners[0]);
        Vector3 topRightVP = this.mainCamera.WorldToViewportPoint(_corners[2]);
        float halfWidthVP = Mathf.Abs(topRightVP.x - bottomLeftVP.x) * 0.5f;
        float halfHeightVP = Mathf.Abs(topRightVP.y - bottomLeftVP.y) * 0.5f;

        float minX = halfWidthVP + screenPadding;
        float maxX = 1f - halfWidthVP - screenPadding;
        float minY = halfHeightVP + screenPadding;
        float maxY = 1f - halfHeightVP - screenPadding;

        if (minX > maxX) viewportPos.x = 0.5f;
        else viewportPos.x = Mathf.Clamp(viewportPos.x, minX, maxX);
        if (minY > maxY) viewportPos.y = 0.5f;
        else viewportPos.y = Mathf.Clamp(viewportPos.y, minY, maxY);

        this.transform.position = this.mainCamera.ViewportToWorldPoint(viewportPos);
    }
    private void OnDestroy()
    {
        EventManager.Instance?.Unsubscribe<WeaponItem, Transform>(NameEvent.Event_ShowInfoWeapon, ShowView);
        EventManager.Instance?.Unsubscribe(NameEvent.Event_HideInfoWeapon, HideView);
    }
}
