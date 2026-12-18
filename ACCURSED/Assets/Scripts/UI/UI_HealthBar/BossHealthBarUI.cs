
using TMPro;
using UnityEngine;

public class BossHealthBarUI : EnemyHealthBarUI
{
    [SerializeField] TextMeshProUGUI bossNameText;

    public static BossHealthBarUI instance;

    protected override void Awake() {
        instance = this;
    }

    public override void SetEnemyData(CharacterData cData) {
        base.SetEnemyData(cData);
        bossNameText.text = cData.characterName;
    }

}
