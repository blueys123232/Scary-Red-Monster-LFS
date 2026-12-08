using Pathfinding;
using System;
using System.Collections;
using System.ComponentModel.Design.Serialization;
using System.IO;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using static UnityEngine.RuleTile.TilingRuleOutput;

public class EnemyAStarAINonGrounded : MonoBehaviour
{
    //WP = Waypoint
    [Header("Movement")]
    [SerializeField] private float nextWPDist = 3f;

    Pathfinding.Path path;
    int currentWP = 0;
    bool reachedEndOfPath = false;
    bool playerInRange = false;
    [SerializeField] float CNPosTime = 2f;
    [SerializeField] float Distance;
    Seeker seeker;
    Rigidbody2D rb2D;
    public UnityEngine.Transform GFX;

    public float newPosModifier;

    private Vector2 newPos;

    [SerializeField] BoxCollider2D detectRange;
    private Vector2 startingPos;

    [Header("Attacking")]
    //All these variables can be adjusted in the inspector so each enemy type can be customised
    [SerializeField] private float attackRange = 1f;
    [SerializeField] private int damage = 10;
    [SerializeField] private float attackCooldown = 1.0f; // Cooldown time between attacks
    private bool IsAttacking = false;
    private UnityEngine.Transform player;



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        seeker = GetComponent<Seeker>();
        rb2D = GetComponent<Rigidbody2D>();
        startingPos = transform.position;
        newPos = startingPos;
        player = GameObject.FindWithTag("Player").transform;

        InvokeRepeating("UpdatePath", 0f, .5f);
        InvokeRepeating("changeNewPos", 0f, CNPosTime);

        Physics2D.IgnoreCollision(GetComponent<Collider2D>(), GameObject.Find("Spikes").GetComponent<Collider2D>());
    }

    void changeNewPos()
    {
        newPos = new Vector2(UnityEngine.Random.Range(startingPos.x - newPosModifier, startingPos.x + newPosModifier), (UnityEngine.Random.Range(startingPos.y - newPosModifier, startingPos.y + newPosModifier)));
        startingPos = newPos;
    }

    void UpdatePath()
    {
        if (playerInRange == true)
        {
            if (seeker.IsDone())
            {
                seeker.StartPath(rb2D.position, GameObject.FindWithTag("Player").transform.position, OnPathComplete);
                //maybe find a way to have the "water" enemies look at the spot they are going too????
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
    }

    void OnPathComplete(Pathfinding.Path p)
    {
        if(p.error == false)
        {
            path = p;
            currentWP = 0;
        }
    }

    private void Update()
    {
        //using the boolean from enemy detection to check if player is in range
        if (playerInRange)
        {
            //if its in range is close enough attack
            //otherwise continue following
            if(Vector2.Distance(transform.position, player.position) <= attackRange)
            {
                AttackPlayerNG();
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
            GetDistance();
            return;
        }
        else
        {
            reachedEndOfPath = false;
        }


        Vector2 direction = ((Vector2)path.vectorPath[currentWP] - rb2D.position).normalized;
        Vector2 force = direction * Time.deltaTime;

        rb2D.AddForce(force);

        //Flip enemy depending on Direction
        //this might behave strangely with the "Non Grounded" enemies
        //might need to add in force.y for vertical movement but more testing needed

        //also may need to keep an eye on LookAt2D incase there are any issues with these two
        //working together
        if (force.x >= 0.01f)
        {
            GFX.localScale = new Vector3(-1f, 1f, 1f);
        }
        else if (force.x <= -0.01f)
        {
            GFX.localScale = new Vector3(1f, 1f, 1f);
        }


    }

    void GetDistance()
    {
        Distance = Vector2.Distance(rb2D.position, path.vectorPath[currentWP]);
        Debug.Log(Distance + " " + nextWPDist);

        if (Distance < nextWPDist)
        {
            currentWP++;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }

    void AttackPlayerNG()
    {
        //!IsAttacking = IsAttacking == False


        //If Enemy hasnt already attacked then attack
        if (!IsAttacking)
        {
            //set IsAttacking true sp there can be a cooldown
            IsAttacking = true;

            //access player health and use the the TakeDamage function to remove amount of health
            //Damage to health is determined by Enemy by a variable in the inspector 
            PlayerHealth pH = player.GetComponent<PlayerHealth>();
            if(pH != null)
            {
                pH.TakeDamage(damage);
            }

            //Once enemy has attacked activate this coroutine to reset attack bool so enemy is able to attack again
            StartCoroutine(resetAttackNG());
        }
    }

    IEnumerator resetAttackNG()
    {
        //use the attack cooldown variable to determine how long before enemy can attack again
        yield return new WaitForSeconds(attackCooldown);
        IsAttacking = false;
    }

    void LookAt2D(UnityEngine.Transform Target2D)
    {
        //Unity has no inbuilt LookAt2D function so make our own
        //Made to be able to give it a different target when we call it

        //Gets the direction of our target
        var dir = (Vector2)Target2D.position - (Vector2)Target2D.position;
        //Gets the angle of our target in Radians, that we convert to Degrees
        var angle = Mathf.Atan2 (dir.x, dir.y) * Mathf.Rad2Deg;

        Quaternion newRot = Quaternion.Euler(Vector3.forward * angle);
        transform.rotation = Quaternion.Slerp(transform.rotation, newRot, 15f * Time.deltaTime);
        //maybe replace that 15f with a variable, depending on if certain enemies behave strangely????
    }

}
