using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Drives the cinematic: walk up to the tower, play the attack combo, celebrate.
/// The limb motion itself lives in keyframed AnimationClips (Assets/Animations);
/// this script only moves the character across the stage, flips Animator parameters,
/// and receives the Animation Events placed on the Attack clip.
/// </summary>
[RequireComponent(typeof(Animator))]
public class WarriorController : MonoBehaviour
{
    public DestructibleTower tower;
    public TrailRenderer swordTrail;
    public float walkSpeed = 2.4f;
    public float stopX = 1.45f;
    public float startDelay = 0.65f;
    public float pauseBeforeAttack = 0.50f;
    public float victoryDelay = 2.0f;

    static readonly int WalkingId = Animator.StringToHash("Walking");
    static readonly int AttackId = Animator.StringToHash("Attack");
    static readonly int VictoryId = Animator.StringToHash("Victory");

    Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (swordTrail) swordTrail.emitting = false;
    }

    IEnumerator Start()
    {
        animator.SetBool(WalkingId, false);
        yield return new WaitForSeconds(startDelay);

        animator.SetBool(WalkingId, true);
        while (transform.position.x < stopX)
        {
            transform.position += Vector3.right * (walkSpeed * Time.deltaTime);
            yield return null;
        }

        animator.SetBool(WalkingId, false);
        yield return new WaitForSeconds(pauseBeforeAttack);
        animator.SetTrigger(AttackId);
    }

    // ---- Animation Events (keyed on Warrior_Attack.anim) ----

    public void OnSwordHit(int strength)
    {
        if (!tower) return;
        Vector3 impactPos = tower.hitPoint ? tower.hitPoint.position : tower.transform.position;
        if (swordTrail)
            impactPos = Vector3.Lerp(swordTrail.transform.position, impactPos, 0.35f);
        tower.TakeHit(strength, impactPos);
        if (tower.IsDestroyed) StartCoroutine(Celebrate());
    }

    public void OnTrail(int on)
    {
        if (swordTrail) swordTrail.emitting = on != 0;
    }

    IEnumerator Celebrate()
    {
        yield return new WaitForSeconds(victoryDelay);
        animator.SetTrigger(VictoryId);
    }

#if ENABLE_LEGACY_INPUT_MANAGER
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
#endif
}
