using UnityEngine;

// STUB: referenced by FinalDay and ObjectiveTrigger, never pasted.
// The exam itself (questions, scoring, DELF grading) is chapter-five work.
public class ExamDELF : MonoBehaviour
{
    public GameObject panel;
    public GameObject certificate;
    public int score;
    public bool passed;

    public void StartExam()
    {
        Debug.Log("[stub] ExamDELF.StartExam");
        if (panel) panel.SetActive(true);
    }

    public void CloseExam(bool didPass)
    {
        passed = didPass;
        if (panel) panel.SetActive(false);
    }
}
