using Leap;
using UnityEngine;

public class XrHandsProvider : MonoBehaviour
{
    public enum HandType
    {
        Left,
        Right
    }

    public enum JointType
    {
        Wrist,
        Palm,
        ThumbTip,
        IndexTip,
        LittleTip
    }

    [SerializeField] private LeapProvider leapProvider;

    private void Awake()
    {
        if (leapProvider == null)
        {
            leapProvider = FindFirstObjectByType<LeapProvider>();
        }
    }

    public bool IsTracked(HandType handType)
    {
        Hand hand = GetLeapHand(handType);
        return hand != null;
    }

    public bool TryGetJointPose(HandType handType, JointType jointType, out Pose pose)
    {
        pose = Pose.identity;

        Hand hand = GetLeapHand(handType);
        if (hand == null)
        {
            return false;
        }

        Vector3 position;
        Quaternion rotation;

        if (!TryGetJointTransform(hand, jointType, out position, out rotation))
        {
            return false;
        }

        pose = new Pose(position, rotation);
        return true;
    }

    public bool TryGetPinchPose(HandType handType, out Pose pinchPose)
    {
        pinchPose = Pose.identity;

        bool hasThumb = TryGetJointPose(handType, JointType.ThumbTip, out Pose thumbPose);
        bool hasIndex = TryGetJointPose(handType, JointType.IndexTip, out Pose indexPose);

        if (!hasThumb || !hasIndex)
        {
            return false;
        }

        Vector3 pinchPosition = (thumbPose.position + indexPose.position) * 0.5f;
        Quaternion pinchRotation = Quaternion.LookRotation(
            (indexPose.position - thumbPose.position).normalized,
            Vector3.up
        );

        pinchPose = new Pose(pinchPosition, pinchRotation);
        return true;
    }

    public float GetPinchStrength(HandType handType, float pinchStartDistance = 0.015f, float pinchEndDistance = 0.05f)
    {
        bool hasThumb = TryGetJointPose(handType, JointType.ThumbTip, out Pose thumbPose);
        bool hasIndex = TryGetJointPose(handType, JointType.IndexTip, out Pose indexPose);

        if (!hasThumb || !hasIndex)
        {
            return 0f;
        }

        float distance = Vector3.Distance(thumbPose.position, indexPose.position);
        float normalized = Mathf.InverseLerp(pinchEndDistance, pinchStartDistance, distance);
        return Mathf.Clamp01(normalized);
    }

    public bool IsPinching(HandType handType, float threshold = 0.7f)
    {
        return GetPinchStrength(handType) >= threshold;
    }

    private Hand GetLeapHand(HandType handType)
    {
        if (leapProvider == null)
        {
            return null;
        }

        Frame frame = leapProvider.CurrentFrame;
        if (frame == null || frame.Hands == null)
        {
            return null;
        }

        bool wantLeft = handType == HandType.Left;

        for (int i = 0; i < frame.Hands.Count; i++)
        {
            Hand hand = frame.Hands[i];

            if (hand != null && hand.IsLeft == wantLeft)
            {
                return hand;
            }
        }

        return null;
    }

    private bool TryGetJointTransform(Hand hand, JointType jointType, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (hand == null)
        {
            return false;
        }

        if (jointType == JointType.Palm)
        {
            position = hand.PalmPosition;
            rotation = hand.Rotation;
            return true;
        }

        if (jointType == JointType.Wrist)
        {
            position = hand.WristPosition;
            rotation = hand.Rotation;
            return true;
        }

        if (jointType == JointType.ThumbTip)
        {
            Bone bone = hand.Thumb.Distal;
            position = bone.NextJoint;
            rotation = bone.Rotation;
            return true;
        }

        if (jointType == JointType.IndexTip)
        {
            Bone bone = hand.Index.Distal;
            position = bone.NextJoint;
            rotation = bone.Rotation;
            return true;
        }

        if (jointType == JointType.LittleTip)
        {
            Bone bone = hand.Pinky.Distal;
            position = bone.NextJoint;
            rotation = bone.Rotation;
            return true;
        }

        return false;
    }
}