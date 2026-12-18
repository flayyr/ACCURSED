using UnityEngine;

public class EndScreenSceneTransition : MonoBehaviour
{
    [SerializeField] string startScene;
    void Update()
    {
        if (Input.GetKey(KeyCode.Escape)) {
            RoomTransitionManager.Instance.BeginTransition(startScene);
        }
    }
}
