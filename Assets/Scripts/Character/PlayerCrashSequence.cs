using UnityEngine;

public enum CrashKind
{
    TrippedForward,
    HeadBonkBackward,
    BodySlamBackward
}

public class PlayerCrashSequence : MonoBehaviour
{
    private bool isCrashing;
    private float elapsed;
    private CrashKind kind;
    private Vector3 startPos;
    private float groundY;
    private Animator animator;

    public void PlayCrash(CrashKind crashKind, float floorY)
    {
        if (isCrashing) return;
        isCrashing = true;
        elapsed = 0f;
        kind = crashKind;
        startPos = transform.position;
        groundY = floorY;

        animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            // Freeze run cycle at impact pose so our physical tumble takes over cleanly
            animator.speed = 0f;
        }
    }

    private void Update()
    {
        if (!isCrashing) return;

        elapsed += Time.unscaledDeltaTime;
        const float duration = 0.62f;
        float t = Mathf.Clamp01(elapsed / duration);
        float easeOut = 1f - Mathf.Pow(1f - t, 2.4f);

        Vector3 pos = startPos;
        Quaternion rot = Quaternion.identity;

        switch (kind)
        {
            case CrashKind.TrippedForward:
                // Shins catch low coffin/gravestone: hop slightly forward & pitch face-first onto the cobblestones
                pos.z = startPos.z + Mathf.Lerp(0f, 1.05f, easeOut);
                pos.y = Mathf.Lerp(startPos.y, groundY + 0.18f, t) + Mathf.Sin(t * Mathf.PI) * 0.42f;
                rot = Quaternion.Euler(Mathf.Lerp(0f, 84f, easeOut), Mathf.Lerp(0f, 12f, easeOut), Mathf.Lerp(0f, -8f, easeOut));
                break;

            case CrashKind.HeadBonkBackward:
                // Clotheslined head on overhead slide arch: snap violently backward flat onto his back!
                pos.z = startPos.z - Mathf.Lerp(0f, 0.95f, easeOut);
                pos.y = Mathf.Lerp(startPos.y, groundY + 0.22f, t) + Mathf.Sin(t * Mathf.PI) * 0.28f;
                rot = Quaternion.Euler(Mathf.Lerp(0f, -86f, easeOut), Mathf.Lerp(0f, -10f, easeOut), Mathf.Lerp(0f, 7f, easeOut));
                break;

            case CrashKind.BodySlamBackward:
                // Rammed full-speed into tall crypt/gate: rebound backward bounce & crumple onto cobblestones
                pos.z = startPos.z - Mathf.Lerp(0f, 1.45f, easeOut);
                pos.y = Mathf.Lerp(startPos.y, groundY + 0.20f, t) + Mathf.Sin(t * Mathf.PI) * 0.36f;
                rot = Quaternion.Euler(Mathf.Lerp(0f, -82f, easeOut), Mathf.Lerp(0f, 22f, easeOut), Mathf.Lerp(0f, -14f, easeOut));
                break;
        }

        transform.position = pos;
        transform.rotation = rot;
    }
}
