using UnityEngine;

// The doorway out of Hassan's house: entering it asks IntroSequence to run the
// exit_house objective (which is what reveals the golden wall outside).
public class PrologueDoor : MonoBehaviour
{
    public IntroSequence intro;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && intro) intro.ExitHouse();
    }
}
