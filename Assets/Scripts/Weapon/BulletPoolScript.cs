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

	private Weapon_AutomaticGun shooter;
	private PracticeStats shotStats; // 子弹发射时所属的统计对象；命中后清空，避免重复或跨局计数。
	private Rigidbody bulletRigidbody;
	private TrailRenderer bulletTrail;
	private ParticleSystem[] bulletParticles;
	private bool isReleased;
	private float maxTravelDistance = Mathf.Infinity;
	private Vector3 launchPosition;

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
		shooter = null;
		shotStats = null;
		maxTravelDistance = Mathf.Infinity;
		ResetState ();

		//Sync rigidbody to the spawn pose so interpolation does not draw from the old position
		if (bulletRigidbody != null)
		{
			bulletRigidbody.position = transform.position;
			bulletRigidbody.rotation = transform.rotation;
		}

		launchPosition = transform.position;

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
		maxTravelDistance = Mathf.Infinity;
		ResetState ();
	}

    /// <summary>
    /// 设置射程限制：武器从对象池取出本子弹对象后调用
    /// </summary>
    public void SetMaxTravelDistance (float maxDistance)
	{
		maxTravelDistance = Mathf.Max (0f, maxDistance);
	}

    /// <summary>
	/// 设置关联的武器和统计对象：武器从对象池取出本子弹对象后调用
	/// </summary>
	public void SetShooter (Weapon_AutomaticGun weapon)
	{
		shooter = weapon;
		shotStats = PracticeStats.Current;
	}

	/// <summary>
	/// 记录命中信息：子弹命中靶子时调用
	/// </summary>
	/// <param name="impactPoint"></param>
	/// <param name="head"></param>
	private void RecordHit(Vector3 impactPoint, bool? head)
	{
		if (shotStats == null || shotStats != PracticeStats.Current) return;
		var stats = shotStats;//使用局部变量保留统计对象引用
		shotStats = null;//清空统计对象引用，保证只在第一次碰撞时记录命中信息
		stats.RecordHit(Vector3.Distance(launchPosition, impactPoint), head);//调用PracticeStats.RecordHit记录命中距离和是否头部命中
    }

	private bool IsWithinRange (Vector3 worldPoint)
	{
		if (float.IsInfinity (maxTravelDistance))
		{
			return true;
		}
		return (worldPoint - launchPosition).sqrMagnitude <= maxTravelDistance * maxTravelDistance;
	}

	private void FixedUpdate () 
	{
		if (float.IsInfinity (maxTravelDistance))
		{
			return;
		}

		//Release at the end of the physics step that reaches the range limit
		Vector3 position = bulletRigidbody != null ? bulletRigidbody.position : transform.position;
		Vector3 offset = position - launchPosition;
		if (offset.sqrMagnitude >= maxTravelDistance * maxTravelDistance)
		{
			ReleaseBullet ();
		}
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
		//A collision reported after the bullet crossed the weapon's range must have no gameplay effect
		Vector3 impactPoint = collision.contactCount > 0 ? collision.GetContact (0).point : transform.position;
		if (!IsWithinRange (impactPoint))
		{
			ReleaseBullet ();
			return;
		}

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

		//头部/身体受击碰撞体通过Tag区分部位
		bool hitHead = collision.gameObject.CompareTag("TargetHead");
		if (hitHead || collision.gameObject.CompareTag("TargetBody")) 
		{
			//受击碰撞体挂在靶子模型下，TargetHealth在父节点上
			TargetHealth targetHealth = collision.gameObject.GetComponentInParent<TargetHealth>();
			if (targetHealth != null && !targetHealth.IsDead && !targetHealth.isHit && shooter != null)
			{
				//弹丸只上报命中和发射枪械；靶子按Tag确定部位并读取枪械的伤害属性计算本次伤害
				targetHealth.OnHit(shooter, hitHead ? HitZone.Head : HitZone.Body);
				RecordHit(impactPoint, hitHead);//记录命中信息
			}
			//Return bullet object to pool
			ReleaseBullet ();
		}

		////未挂载TargetHealth的旧靶子仍使用原来的Target标签逻辑
		//else if (collision.transform.tag == "Target") 
		//{
		//	TargetHealth targetHealth = collision.gameObject.GetComponent<TargetHealth>();
		//	if (targetHealth == null)
		//	{
		//		TargetScript targetScript = collision.gameObject.GetComponent<TargetScript>();
		//		if (targetScript != null && !targetScript.isHit)
		//		{
		//			targetScript.isHit = true;
		//			RecordHit(impactPoint, null);
		//		}
		//	}
		//	//Return bullet object to pool
		//	ReleaseBullet ();
		//}
			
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
