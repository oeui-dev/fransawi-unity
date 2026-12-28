using UnityEngine;

namespace L7it
{
    // Reports what the animator is actually doing a moment after spawn, so the truth travels in
    // the capture log instead of being inferred from a pose in a screenshot.
    public class AnimProbe : MonoBehaviour
    {
        public Animator Anim;
        int _frames;

        void LateUpdate()
        {
            if (Anim == null) return;
            if (++_frames != 20) return;
            var st = Anim.GetCurrentAnimatorStateInfo(0);
            string speed = "n/a";
            foreach (var p in Anim.parameters)
                if (p.name == "speed") speed = Anim.GetFloat("speed").ToString("0.00");
            Debug.Log("[L7it] animstate " + name
                      + " stateHash=" + st.fullPathHash
                      + " normTime=" + st.normalizedTime.ToString("0.000")
                      + " stateSpeed=" + st.speed.ToString("0.00")
                      + " speedParam=" + speed
                      + " ctrl=" + (Anim.runtimeAnimatorController != null ? Anim.runtimeAnimatorController.name : "NULL")
                      + " avatarHuman=" + (Anim.avatar != null && Anim.avatar.isHuman));
        }
    }
}
