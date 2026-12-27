using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Sheep : MonoBehaviour
{
    enum State { Idle, Walk, Backwards, Trot, Run, TurnLeft, TurnRight, SittingDown, Sitting, StandingUp }

    [Header("Movement")]
    public float Acceleration = 3f;
    public float TurnSpeed = 150f;
    public float TurnInPlaceSpeed = 100f;

    [Header("Animation state names")]
    public string walkForwardAnimation = "walk_forward";
    public string walkBackwardAnimation = "walk_backwards";
    public string runForwardAnimation = "run_forward";
    public string turn90LAnimation = "turn_90_L";
    public string turn90RAnimation = "turn_90_R";
    public string trotAnimation = "trot_forward";
    public string sittostandAnimation = "sit_to_stand";
    public string standtositAnimation = "stand_to_sit";

    [Header("Animation tuning")]
    public float walkClipSpeed = 1.2f;
    public float trotClipSpeed = 2.5f;
    public float runClipSpeed = 4.5f;
    public float blendTime = 0.2f;

    [Header("Resting")]
    public Vector2 idleTimeBeforeSitting = new(4f, 12f);
    public float sitDownDuration = 1.5f;
    public float standUpDuration = 1.5f;

    Animator animator;
    Rigidbody body;
    Collider bodyCollider;

    State state = State.Idle;
    float stateTime;
    float sitDelay;

    Vector3 wantedDirection;
    float wantedSpeed;
    bool allowBackwards;

    float speed;
    float turnSide;

    public Vector3 Position => body.position;
    public Vector3 Center => bodyCollider != null ? bodyCollider.bounds.center : body.position;
    public Vector3 Velocity => new(body.linearVelocity.x, 0f, body.linearVelocity.z);

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        bodyCollider = GetComponentInChildren<Collider>();
        animator = GetComponentInChildren<Animator>();

        animator.applyRootMotion = false;
        body.constraints = RigidbodyConstraints.FreezeRotation;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Start()
    {
        sitDelay = Random.Range(idleTimeBeforeSitting.x, idleTimeBeforeSitting.y);
        HoldStandingPose();
    }

    public void SetIntent(Vector3 direction, float targetSpeed, bool canBackUp)
    {
        direction.y = 0f;
        bool hasDirection = direction.sqrMagnitude > 0.001f;
        wantedDirection = hasDirection ? direction.normalized : Vector3.zero;
        wantedSpeed = hasDirection ? targetSpeed : 0f;
        allowBackwards = canBackUp;
    }

    // Used by HerdingAgent to restart an episode
    public void ResetTo(Vector3 position, Quaternion rotation)
    {
        state = State.Idle;
        stateTime = 0f;
        speed = 0f;
        turnSide = 0f;
        SetIntent(Vector3.zero, 0f, false);

        body.position = position;
        body.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;

        sitDelay = Random.Range(idleTimeBeforeSitting.x, idleTimeBeforeSitting.y);
        HoldStandingPose();
    }

    void FixedUpdate()
    {
        bool resting = state is State.SittingDown or State.Sitting or State.StandingUp;
        float targetSpeed = 0f;
        bool wasTurning = turnSide != 0f;
        turnSide = 0f;

        if (!resting && wantedSpeed > 0f)
        {
            Vector3 forward = body.rotation * Vector3.forward;
            float angle = Vector3.SignedAngle(forward, wantedDirection, Vector3.up);
            float turnRate = TurnSpeed;

            if (allowBackwards && Mathf.Abs(angle) > 135f)
            {
                targetSpeed = -wantedSpeed * 0.6f;
                turnRate = 0f;
            }
            else if (Mathf.Abs(speed) < 0.3f && Mathf.Abs(angle) > (wasTurning ? 10f : 60f))
            {
                turnSide = Mathf.Sign(angle);
                turnRate = TurnInPlaceSpeed;
            }
            else targetSpeed = wantedSpeed * Mathf.Clamp(1f - Mathf.Abs(angle) / 150f, 0.2f, 1f);

            float step = Mathf.Min(Mathf.Abs(angle), turnRate * Time.fixedDeltaTime);
            body.MoveRotation(Quaternion.AngleAxis(step * Mathf.Sign(angle), Vector3.up) * body.rotation);
        }

        speed = Mathf.MoveTowards(speed, targetSpeed, Acceleration * Time.fixedDeltaTime);

        Vector3 move = body.rotation * Vector3.forward * speed;
        body.linearVelocity = new Vector3(move.x, body.linearVelocity.y, move.z);
    }

    void Update()
    {
        stateTime += Time.deltaTime;

        switch (state)
        {
            case State.SittingDown:
                if (stateTime >= sitDownDuration)
                {
                    state = State.Sitting;
                    stateTime = 0f;
                }
                return;

            case State.Sitting:
                if (wantedSpeed > 0f) Enter(State.StandingUp);
                return;

            case State.StandingUp:
                if (stateTime >= standUpDuration) Enter(State.Idle);
                return;
        }

        State next = ChooseState();

        if (next != state && stateTime >= 0.25f) Enter(next);
        else if (state == State.Idle && stateTime >= sitDelay && wantedSpeed <= 0f) Enter(State.SittingDown);

        MatchPlaybackSpeed();
    }

    State ChooseState()
    {
        if (turnSide < 0f) return State.TurnLeft;
        if (turnSide > 0f) return State.TurnRight;
        if (speed < -0.1f) return State.Backwards;
        if (speed < 0.15f) return State.Idle;

        float walkToTrot = (walkClipSpeed + trotClipSpeed) * 0.5f;
        float trotToRun = (trotClipSpeed + runClipSpeed) * 0.5f;

        if (speed > trotToRun + (state == State.Run ? -0.3f : 0.3f)) return State.Run;
        if (speed > walkToTrot + (state is State.Trot or State.Run ? -0.25f : 0.25f)) return State.Trot;
        return State.Walk;
    }

    void Enter(State next)
    {
        state = next;
        stateTime = 0f;

        if (next == State.Idle)
        {
            sitDelay = Random.Range(idleTimeBeforeSitting.x, idleTimeBeforeSitting.y);
            HoldStandingPose();
            return;
        }

        animator.speed = 1f;
        string clip = next switch
        {
            State.Walk => walkForwardAnimation,
            State.Backwards => walkBackwardAnimation,
            State.Trot => trotAnimation,
            State.Run => runForwardAnimation,
            State.TurnLeft => turn90LAnimation,
            State.TurnRight => turn90RAnimation,
            State.SittingDown => standtositAnimation,
            _ => sittostandAnimation
        };

        bool gait = next is State.Walk or State.Trot or State.Run or State.Backwards;
        animator.CrossFadeInFixedTime(clip, blendTime, 0, gait ? Random.value * 0.5f : 0f);
    }

    void HoldStandingPose()
    {
        animator.Play(standtositAnimation, 0, 0f);
        animator.speed = 0f;
    }

    void MatchPlaybackSpeed()
    {
        float clipSpeed = state switch
        {
            State.Walk or State.Backwards => walkClipSpeed,
            State.Trot => trotClipSpeed,
            State.Run => runClipSpeed,
            _ => 0f
        };

        if (clipSpeed > 0f) animator.speed = Mathf.Clamp(Mathf.Abs(speed) / clipSpeed, 0.6f, 1.5f);
    }
}