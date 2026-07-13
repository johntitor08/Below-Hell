using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MPSPlayerMovement : NetworkBehaviour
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
        if (IsOwner)
        {
            movement.Tick(rb, horSpeed, verSpeed, Time.deltaTime);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (IsOwner)
        {
            movement.TryConsumeSpeedPickup(collision);
        }
    }
}
