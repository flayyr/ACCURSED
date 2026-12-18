using UnityEngine;

public class EnemyDeath : CharacterDeath
{
    [SerializeField] bool canRespawn = true;
    [SerializeField] int currencyReward = 50;
    [SerializeField] GameObject[] enemyDrops;

    Vector3 startPosition;
    EnemyData eData;

    bool dead = false;

    private void Start()
    {
        eData = GetComponent<EnemyData>();
        if (canRespawn) {
            startPosition = transform.position;
            EnemySpawnManager.Instance.OnRespawnEnemies += Respawn;
        } else {
            bool alreadyDead = dead;
            if (SavesManager.Instance.TryLoadData("Enemy" + ID, out alreadyDead) && alreadyDead) {
                Die();
            }
        }
    }

    //private void OnEnable() {
    //    if (canRespawn) {
    //        EnemySpawnManager.Instance.OnRespawnEnemies += Respawn;
    //    }
    //}

    private void OnDestroy() {
        if (canRespawn) {
            EnemySpawnManager.Instance.OnRespawnEnemies -= Respawn;
        }
    }

    public override void Die()
    {
        dead = true;
        gameObject.SetActive(false);
        if (!canRespawn) {
            SavesManager.Instance.AddData("Enemy" + ID, true);
        }
        if (eData != null && eData.isBoss) {
            BossHealthBarUI.instance.Hide(eData);
        }

        PersistentPlayer.playerDataInstance.pursuingEnemyCount--;

        CurrencyManager.AddCurrency(currencyReward);

        foreach (GameObject obj in enemyDrops) {
            Instantiate(obj).transform.position = transform.position;
        }

        base.Die();
    }

    public void Respawn()
    {
        gameObject.SetActive(true);
        transform.position = startPosition;
        eData.Reset();
    }

    public bool IsDead() { return dead; }
}
