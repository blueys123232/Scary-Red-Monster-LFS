using Pathfinding;
using System;
using System.Collections;
using System.IO;
using Unity.VisualScripting;
using UnityEngine;
using static UnityEngine.RuleTile.TilingRuleOutput;

public class EnemyAStarAI : MonoBehaviour
{
    //WP = Waypoint

    public UnityEngine.Transform GFX;
    [SerializeField] BoxCollider2D detectRange;

    [Header("Movement")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float nextWPDist = 3f;
    [SerializeField] float Distance;

    Pathfinding.Path path;
    int currentWP = 0;
    public bool reachedEndOfPath = false;
    bool playerInRange = false;
    Seeker seeker;
    Rigidbody2D rb2D;

    private Vector2 startingPos, newPos;
    [Header("Animator")]
    [SerializeField] private Animator anim;
    bool isMoving = false;
    //Variables for damaging players

    [Header("Attacking")]
    private UnityEngine.Transform player;
    //All these variables can be adjusted in the inspector so each enemy type can be customised
    [SerializeField] private float attackRange = 1f;
    [SerializeField] private int damage = 10;
    [SerializeField] private float attackCooldown = 1.0f; // Cooldown time between attacks
    private bool IsAttacking = false;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        seeker = GetComponent<Seeker>();
        rb2D = GetComponent<Rigidbody2D>();
        startingPos = transform.position;
        newPos = startingPos;
        player = GameObject.FindWithTag("Player").transform;

        InvokeRepeating("UpdatePath", 0f, .5f);
        InvokeRepeating("changeNewPos", 0f, 5f);

        Physics2D.IgnoreCollision(GetComponent<Collider2D>(), GameObject.Find("Spikes").GetComponent<Collider2D>());
        if (anim == null) Debug.LogError("Animator component not found");
    }

    void changeNewPos()
    {
        newPos = new Vector2(UnityEngine.Random.Range(startingPos.x - 3f, startingPos.x + 3f), startingPos.y);
        startingPos = newPos;
    }

    void UpdatePath()
    {

        if (playerInRange == true)
        {
            if (seeker.IsDone())
            {
                seeker.StartPath(rb2D.position, GameObject.FindWithTag("Player").transform.position, OnPathComplete);
                LookAt2D(player);
            }
        }

        else if (!playerInRange)
        {
            if (seeker.IsDone())
            {
                seeker.StartPath(rb2D.position, startingPos, OnPathComplete);
            }
        }

        if (path != null && path.IsDone())
        {
            if (path.vectorPath != null && path.vectorPath.Count > 0)
            {
                Vector2 finalPoint = path.vectorPath[path.vectorPath.Count - 1];

                float distancetoEnd = Vector2.Distance(rb2D.position, finalPoint);
                if (distancetoEnd <= nextWPDist)
                {
                    isMoving = false;
                    anim.SetBool("isMoving", isMoving);
                }   
                    else
                {
                    isMoving = true;
                    anim.SetBool("isMoving", isMoving);
                }
            }
        }
    }

    void OnPathComplete(Pathfinding.Path p)
    {
        if (p.error == false)
        {
            path = p;
            currentWP = 0;
        }
    }

    private void Update()
    {
        //using the boolean from EnemyDetection check if player is in Range
        if (playerInRange)
        {
            //if its in range and is close enough attack
            //otherwise continue following
            if (Vector2.Distance(transform.position, player.position) <= attackRange)
            {
                AttackPlayer();
            }
        }
    }
    void FixedUpdate()
    {
        if (path == null)
            return;


        if (currentWP >= path.vectorPath.Count)
        {
            reachedEndOfPath = true;
            return;
        }
        else
        {
            reachedEndOfPath = false;
        }

        //Debug.Log(path.vectorPath.Count);

        Vector2 direction = ((Vector2)path.vectorPath[currentWP] - rb2D.position).normalized;
        Vector2 force = direction * speed * Time.deltaTime;

        rb2D.AddForce(force);

        Distance = Vector2.Distance(rb2D.position, path.vectorPath[currentWP]);

        

        if (Distance < nextWPDist)
        {
            currentWP++;
        }

        //Flip enemy sprite based on Direction
        if (force.x >= 0.01f)
        {
            GFX.localScale = new Vector3(-GFX.localScale.x, GFX.localScale.y, 1f);
        }
        else if (force.x <= -0.01f)
        {
            GFX.localScale = new Vector3(GFX.localScale.x, GFX.localScale.y, 1f);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
            anim.SetBool("playerInRange", playerInRange);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
            anim.SetBool("playerInRange", playerInRange);
        }
    }

    void AttackPlayer()
    {
        //if enemy hasnt already attacked then attack 
        if (!IsAttacking)
        {
            //set isAttacking true so there can  a cooldown
            IsAttacking = true;
            //animator.SetBool("IsAttacking", true);

            //access player health and use the TakeDamage function to remove amount of health
            //Damage to health is determined by Enemy by a variable in the inspector
            PlayerHealth pHealth = player.GetComponent<PlayerHealth>();
            if (pHealth != null)
            {
                pHealth.TakeDamage(damage);
            }

            //One enemy has attacked activate this coroutine to reset attack bool so enemy is able to attack again
            StartCoroutine(resetAttack());
        }
    }

    IEnumerator resetAttack()
    {
        //use the attack cooldown variable to determine how long before enemy can attack again
        yield return new WaitForSeconds(attackCooldown);
        IsAttacking = false;
        //animator.SetBool("IsAttacking", false);
    }

    void LookAt2D(UnityEngine.Transform Target)
    {
        //Unity has no inbuilt Lookat2D function so made one for us to use
        //Made it so can give it a different target when we call it 

        //Gets the direction of our target
        var dir = (Vector2)Target.position - (Vector2)Target.position;
        //Gets the angle of our target in Radians, that we then convert to Degrees
        var angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        Quaternion newRot = Quaternion.Euler(Vector3.forward * angle);
        transform.rotation = Quaternion.Slerp(transform.rotation, newRot, 15f * Time.deltaTime);
    }
}