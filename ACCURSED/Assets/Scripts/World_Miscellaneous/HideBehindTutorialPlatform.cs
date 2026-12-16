using UnityEngine;

[DefaultExecutionOrder(100)]
public class HideBehindTutorialPlatform : MonoBehaviour
{
    TutorialPlatformScript tutorialPlatformScript;
    DepthSort depthSort;

    Transform originalBaseTransform;
    Collider2D[] colliders;

    private void Start() {
        tutorialPlatformScript = FindFirstObjectByType<TutorialPlatformScript>();
        tutorialPlatformScript.OnPlatformLowered += Unhide;

        depthSort = GetComponent<DepthSort>();
        originalBaseTransform = depthSort.baseTransform;
        depthSort.baseTransform = tutorialPlatformScript.transform;
        depthSort.UpdateSortOrder();

        colliders = GetComponentsInChildren<Collider2D>();
        foreach (Collider2D collider in colliders) {
            collider.enabled = false;
        }
    }

    private void OnEnable() {
        if(tutorialPlatformScript != null && tutorialPlatformScript.lowered) {
            Unhide();
        }
    }

    private void OnDisable() {
        if (tutorialPlatformScript != null) {
            tutorialPlatformScript.OnPlatformLowered -= Unhide;
        }
    }

    private void Unhide() {
        //Debug.Log("unhiding "+originalBaseTransform);
        depthSort.baseTransform = originalBaseTransform;
        depthSort.UpdateSortOrder();

        foreach (Collider2D collider in colliders) {
            collider.enabled = true;
        }
    }

}
