
using UnityEngine;

public class EnemyAnimationController
{
    private static readonly int IdleId = Animator.StringToHash("IsIdle");
    private static readonly int RunId = Animator.StringToHash("IsRun");
    private static readonly int AttackId = Animator.StringToHash("IsAttack");
    private static readonly int SpecialAttackId = Animator.StringToHash("IsSpecialAttack");
    private static readonly int HurtId = Animator.StringToHash("IsHurt");
    private static readonly int DeathId = Animator.StringToHash("IsDeath");

    private readonly Animator animator;
    private readonly bool hasSpecialAttackParameter;

    public EnemyAnimationController(Animator animator)
    {
        this.animator = animator;
        hasSpecialAttackParameter = HasBoolParameter(animator, SpecialAttackId);
    }

    private static bool HasBoolParameter(Animator targetAnimator, int parameterHash)
    {
        if (targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
            return false;

        AnimatorControllerParameter[] parameters = targetAnimator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].nameHash == parameterHash &&
                parameters[i].type == AnimatorControllerParameterType.Bool)
            {
                return true;
            }
        }

        return false;
    }

    public void PlayIdle()
    {
        SetAnimation("IsIdle");
    }

    public void PlayRun()
    {
        SetAnimation("IsRun");
    }

    public void PlayAttack()
    {
        SetAnimation("IsAttack");
    }

    public void PlaySpecialAttack()
    {
        if (hasSpecialAttackParameter)
            SetAnimation("IsSpecialAttack");
        else
            SetAnimation("IsAttack");
    }

    public void PlayHurt()
    {
        SetAnimation("IsHurt");
    }

    /// <summary>True once the named one-shot state has completed its first play.</summary>
    public bool IsStateFinished(string stateName)
    {
        if (animator == null || !animator.isActiveAndEnabled ||
            animator.runtimeAnimatorController == null || animator.layerCount == 0)
        {
            return true;
        }

        // The requested state's normalized time has not started during entry blending.
        if (animator.IsInTransition(0) &&
            animator.GetNextAnimatorStateInfo(0).IsName(stateName))
        {
            return false;
        }

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

        // The requested one-shot may have been interrupted or the Animator may
        // use a different state name. Treat "not in that state" as finished so
        // the brain's one-shot wait can never lock forever.
        if (!stateInfo.IsName(stateName))
            return true;

        return stateInfo.normalizedTime >= 1f;
    }

    /// <summary>Returns the live Animator state and clip names for diagnostics.</summary>
    public string GetDebugStateDescription()
    {
        if (animator == null || !animator.isActiveAndEnabled ||
            animator.runtimeAnimatorController == null || animator.layerCount == 0)
        {
            return "Animator unavailable";
        }

        AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(0);
        string currentStateName = GetStateName(currentState);
        string currentClips = GetClipNames(animator.GetCurrentAnimatorClipInfo(0));

        if (!animator.IsInTransition(0))
            return $"{currentStateName} | clip: {currentClips}";

        AnimatorStateInfo nextState = animator.GetNextAnimatorStateInfo(0);
        string nextStateName = GetStateName(nextState);
        string nextClips = GetClipNames(animator.GetNextAnimatorClipInfo(0));
        return $"Transition: {currentStateName} [{currentClips}] -> {nextStateName} [{nextClips}]";
    }

    private static string GetStateName(AnimatorStateInfo state)
    {
        if (state.IsName("SpiderIdle")) return "SpiderIdle";
        if (state.IsName("SpiderWalk")) return "SpiderWalk";
        if (state.IsName("SpiderAttack")) return "SpiderAttack";
        if (state.IsName("SpiderHurt")) return "SpiderHurt";
        if (state.IsName("SpiderDeath")) return "SpiderDeath";

        return $"State#{state.shortNameHash}";
    }

    private static string GetClipNames(AnimatorClipInfo[] clips)
    {
        if (clips == null || clips.Length == 0)
            return "none";

        string[] names = new string[clips.Length];
        for (int i = 0; i < clips.Length; i++)
            names[i] = clips[i].clip != null ? clips[i].clip.name : "unknown";

        return string.Join(", ", names);
    }

    public void PlayDeath()
    {
        SetAnimation("IsDeath");
    }

    private void SetAnimation(string parameter)
    {
        bool idle = parameter == "IsIdle";
        bool run = parameter == "IsRun";
        bool attack = parameter == "IsAttack";
        bool specialAttack = parameter == "IsSpecialAttack";
        bool hurt = parameter == "IsHurt";
        bool death = parameter == "IsDeath";

        animator.SetBool(IdleId, idle);
        animator.SetBool(RunId, run);
        animator.SetBool(AttackId, attack);
        if (hasSpecialAttackParameter)
            animator.SetBool(SpecialAttackId, specialAttack);
        animator.SetBool(HurtId, hurt);
        animator.SetBool(DeathId, death);
    }
}
