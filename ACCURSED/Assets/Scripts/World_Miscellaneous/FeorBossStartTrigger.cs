using UnityEngine;

public class FeorBossStartTrigger : MonoBehaviour
{
    [SerializeField] GameObject bossGameObject;

    public void StartFight() {
        bossGameObject.SetActive(true);
    }
}
