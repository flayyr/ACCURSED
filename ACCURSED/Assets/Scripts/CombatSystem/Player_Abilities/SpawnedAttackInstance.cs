using UnityEngine;

public class SpawnedAttackInstance : MonoBehaviour
{
    [SerializeField] HitBox[] hitBoxes;
    [Header("Animation")]
    [SerializeField] Animator animator;
    [SerializeField] int randomAnimationCount = 1;

    float animationTimer = 0;

    public void SetAttackData(CharacterData cData, ActionSO attackAction, ref HurtBox parentHurtbox, VFXSpawner vfxSpawner, float duration, ActionSO overrideAction)
    {
        foreach (HitBox hitBox in hitBoxes)
        {
            hitBox.SetAttackData(cData, attackAction, overrideAction);
            hitBox.SetVFXSpawner(vfxSpawner);
            parentHurtbox.AddPersonalHitBox(hitBox.gameObject);
        }

        if(animator != null) {
            if (duration <= 0) 
                animator.SetBool("Finished", true);
            else
                animationTimer = duration;

            if (randomAnimationCount > 1) {
                int randomIndex = Random.Range(0, randomAnimationCount);
                animator.SetInteger("RandomIndex", randomIndex);
            }
        }
    }

    private void Update() {
        if(animationTimer>0) {
            animationTimer -= Time.deltaTime;
            if (animationTimer <= 0) {
                animator.SetBool("Finished", true);
            }
        }
    }

    public void SetAnimationDirection(Vector2 dir)
    {
        if(dir==Vector2.up)
            animator.SetInteger("Direction", 0);
        else if(dir==Vector2.right)
            animator.SetInteger("Direction", 1);
        else if(dir==Vector2.down)
            animator.SetInteger("Direction", 2);
        else if(dir==Vector2.left)
            animator.SetInteger("Direction", 3);
    }

    public void OnAnimationFinish()
    {
         Destroy(gameObject);
    }
}
