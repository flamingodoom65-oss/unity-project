using UnityEngine;

// Use a shallow trigger at floor height. The solid floor still handles grounding.
[RequireComponent(typeof(BoxCollider))]
public sealed class FootstepSurface : MonoBehaviour
{
    [SerializeField] AudioClip left, right;
    public AudioClip Step(bool leftFoot) => leftFoot ? left : right;

    void Reset() => GetComponent<BoxCollider>().isTrigger = true;
}
