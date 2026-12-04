using UnityEngine;

public abstract class BossState : IState
{
    protected readonly BossController boss;
    protected float time;

    float chaseAt = -1f;

    protected BossState(BossController boss)
    {
        this.boss = boss;
    }

    public virtual void Enter()
    {
        time = 0f;
        chaseAt = -1f;
        OnEnter();
    }

    public void Tick()
    {
        time += Time.deltaTime;
        OnTick();

        if (chaseAt >= 0f && time >= chaseAt && boss.IsCurrentState(this))
            Go(new ChaseState(boss));
    }

    public virtual void Exit()
    {
        OnExit();
    }

    protected void Go(IState next)
    {
        boss.ChangeState(next);
    }

    protected void ChaseAfter(float seconds)
    {
        chaseAt = time + Mathf.Max(0f, seconds);
    }

    protected virtual void OnEnter() { }
    protected virtual void OnTick() { }
    protected virtual void OnExit() { }
}
