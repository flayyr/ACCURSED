using UnityEngine;
using UnityEngine.SceneManagement;

[ExecuteInEditMode]
[DefaultExecutionOrder(-50)]
public class AspectObject : MonoBehaviour
{
    [SerializeField] private AspectSO aspectSO;

    private void Update()
    {
        if (aspectSO != null)
        {
            transform.position = aspectSO.position;
            aspectSO.sceneName = SceneManager.GetActiveScene().name;
        }
    }

    public void Move(Vector3 moveAmount)
    {
        aspectSO.position += moveAmount;
    }

    public void ResetPosition()
    {
        aspectSO.position = aspectSO.originPosition;
    }
}
