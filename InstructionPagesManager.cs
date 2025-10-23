using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InstructionPagesManager : MonoBehaviour
{
    [TextArea(3, 10)]
    public string[] instructionPages;

    public TMP_Text instructionText;
    private int currentPage = 0;

    void Start()
    {
        UpdatePage();
    }

    public void UpdatePage()
    {
        if (instructionPages.Length > 0)
        {
            instructionText.text = instructionPages[currentPage];
        }
    }

    public void NextPage()
    {
        if (currentPage < instructionPages.Length - 1)
        {
            currentPage++;
            UpdatePage();
        }
    }

    public void PreviousPage()
    {
        if (currentPage > 0)
        {
            currentPage--;
            UpdatePage();
        }
    }

    
    public void CloseInstructionsPanel()
    {
        gameObject.SetActive(false);
    }

    public void OpenInstructionsPanel()
    {
        gameObject.SetActive(true);
    }
}
