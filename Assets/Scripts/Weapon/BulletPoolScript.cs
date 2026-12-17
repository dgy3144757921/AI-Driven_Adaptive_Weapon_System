using UnityEngine;
using System.Collections;

public class BulletPoolScript : MonoBehaviour {

	[Range(5, 100)]
	[Tooltip("After how long time should the bullet be returned to the pool?")]
	public float destroyAfter;
	[Tooltip("If enabled the bullet returns to the pool on impact")]
	public bool destroyOnImpact = false;
	[Tooltip("Minimum time after impact that the bullet returns to the pool")]
	public float minDestroyTime;
	[Tooltip("Maximum time after impact that the bullet returns to the pool")]
	public float maxDestroyTime;

	[Header("Impact Effect Prefabs")]
	public Transform [] bloodImpactPrefabs;
	public Transform [] metalImpactPrefabs;
	public Transform [] dirtImpactPrefabs;
	public Transform []	concreteImpactPrefabs;

	[Header("Object Pool")]
	[Tooltip("Leave empty to find the ObjectPool on a parent automatically")]
	public ObjectPool objectPool;

	private Rigidbody bulletRigidbody;
	private TrailRenderer bulletTrail;
	private ParticleSystem[] bulletParticles;
	private bool isReleased;

	private void Awake () 
	{
		bulletRigidbody = GetComponent<Rigidbody> ();
		bulletTrail = GetComponentInChildren<TrailRenderer> (true);
		bulletParticles = GetComponentsInChildren<ParticleSystem> (true);

		if (objectPool == null)
		{
			objectPool = GetComponentInParent<ObjectPool> ();
		}
		if (objectPool == null)
		{
			objectPool = FindFirstObjectByType<ObjectPool> ();
		}
	}

	private void OnEnable () 
	{
		isReleased = false;
		ResetState ();

		//Sync rigidbody to the spawn pose so interpolation does not draw from the old position
		if (bulletRigidbody != null)
		{
			bulletRigidbody.position = transform.position;
			bulletRigidbody.rotation = transform.rotation;
		}

		//ParticleSystem only auto-plays on first creation, restart it on every reuse
		if (bulletParticles != null)
		{
			for (int i = 0; i < bulletParticles.Length; i++)
			{
				if (bulletParticles [i] != null)
				{
					bulletParticles [i].Play (true);
				}
			}
		}

		//Start destroy timer
		StartCoroutine (DestroyAfter ());
	}

	private void OnDisable () 
	{
		StopAllCoroutines ();
		ResetState ();
	}

	private void ResetState () 
	{
		//Reset velocity so a pooled bullet does not keep the previous shot's motion
		if (bulletRigidbody != null)
		{
			bulletRigidbody.linearVelocity = Vector3.zero;
			bulletRigidbody.angularVelocity = Vector3.zero;
		}
		//Clear trail left from the previous shot
		if (bulletTrail != null)
		{
			bulletTrail.Clear ();
		}
		//Clear particles left from the previous shot
		if (bulletParticles != null)
		{
			for (int i = 0; i < bulletParticles.Length; i++)
			{
				if (bulletParticles [i] != null)
				{
					bulletParticles [i].Stop (true, ParticleSystemStopBehavior.StopEmittingAndClear);
				}
			}
		}
	}

	private void ReleaseBullet () 
	{
		if (isReleased)
		{
			return;
		}
		isReleased = true;
		StopAllCoroutines ();
		ResetState ();

		if (objectPool != null)
		{
			objectPool.Release (gameObject);
		}
		else
		{
			Destroy (gameObject);
		}
	}

	//If the bullet collides with anything
	private void OnCollisionEnter (Collision collision) 
	{
		//If destroy on impact is false, start 
		//coroutine with random destroy timer
		if (!destroyOnImpact) 
		{
			StartCoroutine (DestroyTimer ());
		}
		//Otherwise, return bullet to the pool on impact
		else 
		{
			ReleaseBullet ();
		}

		//Ignore collision if bullet collides with "Player" tag
		if (collision.gameObject.tag == "Player") 
		{
			//Physics.IgnoreCollision (collision.collider);
			Debug.LogWarning("Collides with player");
			//Physics.IgnoreCollision(GetComponent<Collider>(), GetComponent<Collider>());


			Physics.IgnoreCollision(collision.collider, GetComponent<Collider>());

		}

		//If bullet collides with "Blood" tag
		if (collision.transform.tag == "Blood") 
		{
			//Instantiate random impact prefab from array
			Instantiate (bloodImpactPrefabs [Random.Range 
				(0, bloodImpactPrefabs.Length)], transform.position, 
				Quaternion.LookRotation (collision.contacts [0].normal));
			//Return bullet object to pool
			ReleaseBullet ();
		}

		//If bullet collides with "Metal" tag
		if (collision.transform.tag == "Metal") 
		{
			//Instantiate random impact prefab from array
			Instantiate (metalImpactPrefabs [Random.Range 
				(0, bloodImpactPrefabs.Length)], transform.position, 
				Quaternion.LookRotation (collision.contacts [0].normal));
			//Return bullet object to pool
			ReleaseBullet ();
		}

		//If bullet collides with "Dirt" tag
		if (collision.transform.tag == "Dirt") 
		{
			//Instantiate random impact prefab from array
			Instantiate (dirtImpactPrefabs [Random.Range 
				(0, bloodImpactPrefabs.Length)], transform.position, 
				Quaternion.LookRotation (collision.contacts [0].normal));
			//Return bullet object to pool
			ReleaseBullet ();
		}

		//If bullet collides with "Concrete" tag
		if (collision.transform.tag == "Concrete") 
		{
			//Instantiate random impact prefab from array
			Instantiate (concreteImpactPrefabs [Random.Range 
				(0, bloodImpactPrefabs.Length)], transform.position, 
				Quaternion.LookRotation (collision.contacts [0].normal));
			//Return bullet object to pool
			ReleaseBullet ();
		}

		//If bullet collides with "Target" tag
		if (collision.transform.tag == "Target") 
		{
			//Toggle "isHit" on target object
			collision.transform.gameObject.GetComponent
				<TargetScript>().isHit = true;
			//Return bullet object to pool
			ReleaseBullet ();
		}
			
		//If bullet collides with "ExplosiveBarrel" tag
		if (collision.transform.tag == "ExplosiveBarrel") 
		{
			//Toggle "explode" on explosive barrel object
			collision.transform.gameObject.GetComponent
				<ExplosiveBarrelScript>().explode = true;
			//Return bullet object to pool
			ReleaseBullet ();
		}

		//If bullet collides with "GasTank" tag
		if (collision.transform.tag == "GasTank") 
		{
			//Toggle "isHit" on gas tank object
			collision.transform.gameObject.GetComponent
				<GasTankScript> ().isHit = true;
			//Return bullet object to pool
			ReleaseBullet ();
		}
	}

	private IEnumerator DestroyTimer () 
	{
		//Wait random time based on min and max values
		yield return new WaitForSeconds
			(Random.Range(minDestroyTime, maxDestroyTime));
		//Return bullet object to pool
		ReleaseBullet ();
	}

	private IEnumerator DestroyAfter () 
	{
		//Wait for set amount of time
		yield return new WaitForSeconds (destroyAfter);
		//Return bullet object to pool
		ReleaseBullet ();
	}
}
