using UnityEngine;

/// <summary>
/// Câmera suave para seguir a jogadora a pé na cena Girl power 1- Sorvete.
/// Desativa conflitos de Cinemachine quando ativo.
/// </summary>
public class SorveteCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 7f;
    [SerializeField] private Vector2 minBounds = new Vector2(8f, -12f);
    [SerializeField] private Vector2 maxBounds = new Vector2(82f, 48f);

    private float fixedZ;

    private void Awake()
    {
        fixedZ = transform.position.z;

        GameObject vcam = GameObject.Find("Virtual Camera");
        if (vcam != null) vcam.SetActive(false);

        Behaviour brain = GetComponent("CinemachineBrain") as Behaviour;
        if (brain != null) brain.enabled = false;
    }

    private void Start()
    {
        if (target == null && SorvetePlayerController.Instance != null)
        {
            target = SorvetePlayerController.Instance.transform;
        }

        if (target != null)
        {
            transform.position = ClampTarget(target.position);
        }
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void SetBounds(Vector2 min, Vector2 max)
    {
        minBounds = min;
        maxBounds = max;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = ClampTarget(target.position);
        transform.position = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);
    }

    private Vector3 ClampTarget(Vector3 pos)
    {
        float x = Mathf.Clamp(pos.x, minBounds.x, maxBounds.x);
        float y = Mathf.Clamp(pos.y, minBounds.y, maxBounds.y);
        return new Vector3(x, y, fixedZ);
    }
}
