using UnityEngine;
using System.Collections;

public class CasingPoolScript : MonoBehaviour {

	[Header("Force X")]
	[Tooltip("Minimum force on X axis")]
	public float minimumXForce;		
	[Tooltip("Maimum force on X axis")]
	public float maximumXForce;
	[Header("Force Y")]
	[Tooltip("Minimum force on Y axis")]
	public float minimumYForce;
	[Tooltip("Maximum force on Y axis")]
	public float maximumYForce;
	[Header("Force Z")]
	[Tooltip("Minimum force on Z axis")]
	public float minimumZForce;
	[Tooltip("Maximum force on Z axis")]
	public float maximumZForce;
	[Header("Rotation Force")]
	[Tooltip("Minimum initial rotation value")]
	public float minimumRotation;
	[Tooltip("Maximum initial rotation value")]
	public float maximumRotation;
	[Header("Despawn Time")]
	[Tooltip("How long after spawning that the casing is returned to the pool")]
	public float despawnTime;

	[Header("Audio")]
	public AudioClip[] casingSounds;
	public AudioSource audioSource;

	[Header("Spin Settings")]
	//How fast the casing spins
	[Tooltip("How fast the casing spins over time")]
	public float speed = 2500.0f;

	[Header("Object Pool")]
	[Tooltip("Leave empty to find the ObjectPool on a parent automatically")]
	public ObjectPool objectPool;

	private Rigidbody casingRigidbody;
	private bool isReleased;

	private void Awake () 
	{
		casingRigidbody = GetComponent<Rigidbody> ();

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

		if (casingRigidbody != null)
		{
			//Sync rigidbody to the spawn pose so interpolation does not draw from the old position
			casingRigidbody.position = transform.position;
			casingRigidbody.rotation = transform.rotation;

			//Random rotation of the casing
			casingRigidbody.AddRelativeTorque (
				Random.Range(minimumRotation, maximumRotation), //X Axis
				Random.Range(minimumRotation, maximumRotation), //Y Axis
				Random.Range(minimumRotation, maximumRotation)  //Z Axis
				* Time.deltaTime);

			//Random direction the casing will be ejected in
			casingRigidbody.AddRelativeForce (
				Random.Range (minimumXForce, maximumXForce),  //X Axis
				Random.Range (minimumYForce, maximumYForce),  //Y Axis
				Random.Range (minimumZForce, maximumZForce)); //Z Axis
		}

		//Set random rotation at start
		transform.rotation = Random.rotation;
		if (casingRigidbody != null)
		{
			casingRigidbody.rotation = transform.rotation;
		}

		//Start the remove/return coroutine
		StartCoroutine (RemoveCasing ());
		//Start play sound coroutine
		StartCoroutine (PlaySound ());
	}

	private void OnDisable () 
	{
		StopAllCoroutines ();
		ResetState ();
	}

	private void ResetState () 
	{
		if (casingRigidbody != null)
		{
			casingRigidbody.linearVelocity = Vector3.zero;
			casingRigidbody.angularVelocity = Vector3.zero;
		}
		if (audioSource != null)
		{
			audioSource.Stop ();
		}
	}

	private void ReleaseCasing () 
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

	private void FixedUpdate () 
	{
		//Spin the casing based on speed value
		transform.Rotate (Vector3.right, speed * Time.deltaTime);
		transform.Rotate (Vector3.down, speed * Time.deltaTime);
	}

	private IEnumerator PlaySound () 
	{
		//Wait for random time before playing sound clip
		yield return new WaitForSeconds (Random.Range(0.25f, 0.85f));
		//Get a random casing sound from the array 
		audioSource.clip = casingSounds
			[Random.Range(0, casingSounds.Length)];
		//Play the random casing sound
		audioSource.Play();
	}

	private IEnumerator RemoveCasing () 
	{
		//Return the casing after set amount of seconds
		yield return new WaitForSeconds (despawnTime);
		//Return casing object to pool
		ReleaseCasing ();
	}
}
