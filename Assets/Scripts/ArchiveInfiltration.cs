using System.Collections.Generic;
using UnityEngine;

// TEMPORARY STUB. His ArchiveInfiltration (chapter 4 heist) arrived with many lines
// dropped - half a dozen calls lost their opening, e.g. "guard.body.position,
// target.position, guard.speed*Time.deltaTime);" with the MoveTowards call missing -
// so the real class cannot be reconstructed without guessing. The chapter-4 build
// restores it from his text; until then this keeps the rest of the project compiling.
public class ArchiveInfiltration : MonoBehaviour
{
    public static ArchiveInfiltration I;

    public GameObject checkpointPanel, archiveDoor;
    public bool active;

    void Awake() { I = this; }

    public void StartInfiltration()
    {
        Debug.Log("[stub] ArchiveInfiltration.StartInfiltration");
        active = true;
    }
}
