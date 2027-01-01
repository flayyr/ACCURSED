using UnityEngine;

public class DirectionalHitBoxManager : MonoBehaviour
{
    [SerializeField] CharacterData cData;
    [SerializeField] GameObject upHitBox;
    [SerializeField] GameObject rightHitBox;
    [SerializeField] GameObject downHitBox;
    [SerializeField] GameObject leftHitBox;

    GameObject currentlyEnabled;

    Collider2D[] colliders;

    private void Awake()
    {
        cData.characterRef.cActionManager.OnEndAction += ResetColliders;
        upHitBox.gameObject.SetActive(false);
        rightHitBox.gameObject.SetActive(false);
        downHitBox.gameObject.SetActive(false);
        leftHitBox.gameObject.SetActive(false);
    }

    private void Start()
    {
        currentlyEnabled = upHitBox;

        colliders = new Collider2D[12];
        colliders[0] = upHitBox.GetComponent<CircleCollider2D>();
        colliders[1] = upHitBox.GetComponent<BoxCollider2D>();
        colliders[2] = upHitBox.GetComponent<PolygonCollider2D>();

        colliders[3] = rightHitBox.GetComponent<CircleCollider2D>();
        colliders[4] = rightHitBox.GetComponent<BoxCollider2D>();
        colliders[5] = rightHitBox.GetComponent<PolygonCollider2D>();

        colliders[6] = downHitBox.GetComponent<CircleCollider2D>();
        colliders[7] = downHitBox.GetComponent<BoxCollider2D>();
        colliders[8] = downHitBox.GetComponent<PolygonCollider2D>();
    
        colliders[9] = leftHitBox.GetComponent<CircleCollider2D>();
        colliders[10] = leftHitBox.GetComponent<BoxCollider2D>();
        colliders[11] = leftHitBox.GetComponent<PolygonCollider2D>();
    }

    private void Update()
    {
        if (cData.facingDirection == Vector2.up)
        {
            SwitchEnabled(upHitBox);
        }
        else if (cData.facingDirection == Vector2.right)
        {
            SwitchEnabled(rightHitBox);
        }
        else if(cData.facingDirection == Vector2.down)
        {
            SwitchEnabled(downHitBox);
        }
        else
        {
            SwitchEnabled(leftHitBox);
        }
    }

    private void SwitchEnabled(GameObject target)
    {
        currentlyEnabled.SetActive(false);
        target.SetActive(true);
        currentlyEnabled = target;
    }

    private void ResetColliders()
    {
        foreach (var collider in colliders)
        {
            collider.enabled = false;
        }
        gameObject.SetActive(false);
    }
}
