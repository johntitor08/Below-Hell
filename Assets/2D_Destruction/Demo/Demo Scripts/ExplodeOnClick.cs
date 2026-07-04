using UnityEngine;

[RequireComponent(typeof(Explodable))]
public class ExplodeOnClick : MonoBehaviour {

	private Explodable explodable;

	void Start()
	{
        explodable = GetComponent<Explodable>();

	}

	void OnMouseDown()
	{
        explodable.Explode();
		ExplosionForce explosionForce = FindObjectOfType<ExplosionForce>();
        explosionForce.DoExplosion(transform.position);

	}

}