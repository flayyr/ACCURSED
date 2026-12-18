using UnityEngine;

[RequireComponent(typeof(Camera))]
public class AspectRatioLocker : MonoBehaviour {
    public float targetAspect = 16f / 9f;

    private Camera cam;
    private int lastWidth;
    private int lastHeight;

    void Awake() {
        cam = GetComponent<Camera>();
        ApplyViewport();
    }

    void Update() {
        if (Screen.width != lastWidth || Screen.height != lastHeight)
            ApplyViewport();
    }

    void ApplyViewport() {
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        if (lastHeight == 0) return;

        float windowAspect = (float)lastWidth / lastHeight;
        float scaleHeight = windowAspect / targetAspect;

        if (scaleHeight < 1f) {
            // Letterbox (black bars top/bottom)
            cam.rect = new Rect(0f, (1f - scaleHeight) / 2f, 1f, scaleHeight);
        } else {
            // Pillarbox (black bars left/right)
            float scaleWidth = 1f / scaleHeight;
            cam.rect = new Rect((1f - scaleWidth) / 2f, 0f, scaleWidth, 1f);
        }
    }
}
