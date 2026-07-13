using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SPSMovement : MonoBehaviour
{
    [SerializeField] private float horSpeed;
    [SerializeField] private float verSpeed;
    private Rigidbody2D rb;
    private readonly SpeedBoostMovement movement = new();

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        movement.Tick(rb, horSpeed, verSpeed, Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        movement.TryConsumeSpeedPickup(collision);
    }
}
