using System.Collections.Generic;
using UnityEngine;

public enum CircleType
{
    Inner,
    Middle,
    Outer
}

public class BullsEyeManager : MonoBehaviour
{
    public int OnInnerCircleCount => onInnerCircleCount;
    public int OnMiddleCircleCount => onMiddleCircleCount - onInnerCircleCount;
    public int OnOuterCircleCount => onOuterCircleCount - onMiddleCircleCount;

    int onInnerCircleCount = 0;
    int onMiddleCircleCount = 0;
    int onOuterCircleCount = 0;

    public BullsEyeCircle InnerCircle;
    public BullsEyeCircle MiddleCircle;
    public BullsEyeCircle OuterCircle;

    void Start()
    {
        InnerCircle.OnEnter.AddListener(IncrementCircleCount);
        InnerCircle.OnLeave.AddListener(DecrementCircleCount);

        MiddleCircle.OnEnter.AddListener(IncrementCircleCount);
        MiddleCircle.OnLeave.AddListener(DecrementCircleCount);

        OuterCircle.OnEnter.AddListener(IncrementCircleCount);
        OuterCircle.OnLeave.AddListener(DecrementCircleCount);
    }

    void IncrementCircleCount(CircleType circleType)
    {
        switch (circleType)
        {
            case CircleType.Inner:
                onInnerCircleCount++;
                break;
            case CircleType.Middle:
                onMiddleCircleCount++;
                break;
            case CircleType.Outer:
                onOuterCircleCount++;
                break;
        }
    }

    void DecrementCircleCount(CircleType circleType)
    {
        switch (circleType)
        {
            case CircleType.Inner:
                onInnerCircleCount--;
                break;
            case CircleType.Middle:
                onMiddleCircleCount--;
                break;
            case CircleType.Outer:
                onOuterCircleCount--;
                break;
        }
    }
}
