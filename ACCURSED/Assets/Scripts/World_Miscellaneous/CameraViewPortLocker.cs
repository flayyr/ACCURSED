using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class CanvasViewportLocker : MonoBehaviour {
    public Camera targetCamera;
    [SerializeField] int sortingOrder;

    private Canvas canvas;
    private RectTransform rectTransform;

    void Awake() {
        canvas = GetComponent<Canvas>();
        rectTransform = GetComponent<RectTransform>();
        if (targetCamera == null)
            targetCamera = Camera.main;

        //if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == null) {
            //Debug.Log("set camera");
            canvas.worldCamera = targetCamera;
        canvas.sortingLayerName = "UI";
        canvas.sortingOrder = sortingOrder;
        //}
    }

    //void LateUpdate() {
    //    if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) {
    //        Rect viewport = targetCamera.rect;

    //        rectTransform.anchorMin = new Vector2(viewport.x, viewport.y);
    //        rectTransform.anchorMax = new Vector2(viewport.x + viewport.width, viewport.y + viewport.height);
    //        rectTransform.offsetMin = Vector2.zero;
    //        rectTransform.offsetMax = Vector2.zero;
    //    }
    //}
}