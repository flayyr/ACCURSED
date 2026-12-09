using System;
using UnityEngine;

[Serializable]
public class VFX : MonoBehaviour
{
    [SerializeField] float lifeTime = 1;
    public bool doNotRotate { get; set; }
    [HideInInspector]public bool animated;//planning to deprecate this, thats why I hid it

    int direction;//0-3:up,right,down,left
    Animator animator;

    private void Awake() {
        Invoke("DestroySelf", lifeTime);
        if (animated)
        {
            animator = GetComponent<Animator>();
        }
    }

    void DestroySelf() {
        Destroy(gameObject);
    }

    public void SetDirection(int dir)//planning to deprecate this cus I dont think it makes sense anymore
    {
        direction = dir;
        if(animated)
            animator.SetInteger("Direction", dir);
    }
}
