using UnityEngine;

public class MinigameEnemy : MonoBehaviour, IDamageable
{
    public bool CanTakeDamage = true;
    [SerializeField] int _enemyHealth;
    [SerializeField] Rigidbody _rb;
    [SerializeField] BoxCollider _collider;
    [SerializeField] Animator _animator;

    [SerializeField] Vector3 _launchAngle;

    bool IDamageable.CanTakeDamage => CanTakeDamage;
    private void OnTriggerEnter(Collider other)
    {
        if (_enemyHealth > 0)
        {
                       Hitbox hitbox = other.GetComponent<Hitbox>();
            if(hitbox != null)
            {
                ProcessHitbox(other.GetComponent<Hitbox>());
            }
        }

        if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            _animator.SetTrigger("Land");
        }
    }

    public void ProcessHitbox(Hitbox hitbox)
    {
        TakeDamage(hitbox.Damage);
    }

    public void TakeDamage(int incomingDamage)
    {
        _enemyHealth -= incomingDamage;
        if (_enemyHealth <= 0 && CanTakeDamage)
        {
            Die();
        }
    }

    void Die()
    {
        CanTakeDamage = false;
        //GlobalInstance.AddScore();
        MinigameCMD.CompleteMinigame();
        OnDeath();
    }
    public virtual void OnDeath()
    {
        _animator.SetBool("isDead", true);
        _rb.AddForce(_launchAngle);
        _rb.useGravity = true;
        Debug.Log("I am dead");
    }

    public virtual void OnStartEnemy()
    {
        
    }
    void MoveForward()
    {
        
    }
    void Jump()
    {
        _rb.useGravity = true;
        _rb.AddForce(Vector3.up * 200);

    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Jump();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
