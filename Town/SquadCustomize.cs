using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SquadCustomize : MonoBehaviour
{
    /// <summary>
    /// Manages the squad customization menu.
    /// </summary>

    public static Squad squadActive = null;
    public static Unit selectedUnit = null;
    public static string unitDescription = "", unitKeywords = "";

    [SerializeField] List<Squad> squads;
    [SerializeField] List<GameObject> squadButtons;
    [SerializeField] TMP_Text errorText;
    [TextArea(1, 2), SerializeField] string notEnoughUnits, tooManyDuplicates;
    [SerializeField] TMP_InputField nameInput;
    [SerializeField] TMP_Text artifactsText;
    [SerializeField] GameObject unitsMenu;
    [SerializeField] RequirementSet artifactRequirements;
    [SerializeField] ScrollPanel artifactsPanel;
    [SerializeField] List<LineupCustomize> lineupButtons;
    [SerializeField] LineupCustomize noLineupButtons;
    [SerializeField] UnitOptions unitOptions;
    [SerializeField] UnitDisplay dragAndDropUnit;
    [SerializeField] GameObject squadSelectUI, squadCustomizeUI;
    [SerializeField] List<DialogueEvent> events;
    [SerializeField] TMP_Text unitText, keywordText;

    GameObject textBox;
    Artifact a;
    List<ArtifactButton> artifactButtons = new List<ArtifactButton>();

    // Start is called before the first frame update.
    void Start()
    {
        textBox = unitText.transform.parent.gameObject;
    }

    // Update is called once per frame.
    void Update()
    {
        unitText.text = unitDescription;
        keywordText.text = unitKeywords;
        textBox.SetActive(unitDescription != "");

        // Press 'Escape' to leave the current menu.
        if (Input.GetKeyDown(KeyCode.Escape)
            && DialogueScene.isDone)
        {
            if (Town.menuLayer == 2)
                EndCustomize();
            else
                CloseMenu();
        }

        if (Input.GetMouseButtonUp(0))
            selectedUnit = null;
        dragAndDropUnit.gameObject.SetActive(selectedUnit);
        if (selectedUnit)
        {
            Vector3 cursorPos = Camera.main
                .ScreenToWorldPoint(Input.mousePosition);

            dragAndDropUnit.transform.position = new Vector3
                (cursorPos.x,
                cursorPos.y,
                0);

            if (dragAndDropUnit.unit != selectedUnit
                || dragAndDropUnit.colour != Master.colours[squadActive.colour])
                dragAndDropUnit.ChangeUnit(selectedUnit, squadActive.colour, true);
        }

    }

    public void OpenMenu()
    {
        // Open and refresh the menu.
        gameObject.SetActive(true);
        Town.menuLayer = 1;
        UpdateSquadButtons();
    }

    public static void UpdateUnitDescriptions(Unit unit)
    {
        unitDescription = unit.GetDescription();

        // Keyword description.
        unitKeywords = "";
        foreach (Keyword keyword in Master.keywords)
            if (unit.keywords.Contains(keyword.name))
                unitKeywords += keyword.description + "\n";
        foreach (Unit u in unit.keywordUnits)
            unitKeywords += u.KeywordDescription() + "\n";
    }
    public static void UpdateArtifactDescriptions(ArtifactButton artifact)
    {
        unitDescription = artifact.GetDescription();
        unitKeywords = artifact.artifact.KeywordDescription();
    }

    public void Drag(Unit unit)
    {
        selectedUnit = unit;
        UnitHoverExit();
    }

    void UpdateSquadButtons()
    {
        /// <summary>Set the button colors and names based on the corresponding squads.</summary>

        GameObject button;
        Transform buttonTransform;

        for (int b = 0; b < squadButtons.Count; b++)
        {
            button = squadButtons[b];
            button.GetComponent<Image>().color = Master
                .colours[squads[b].colour]
                .physicalColour;
            buttonTransform = button.transform.GetChild(0);
            buttonTransform.GetComponent<TMP_Text>().text = squads[b].squadName;
        }
    }

    public void StartCustomize()
    {
        ///<summary>Load the screen for squad customization.</summary>

        Master.OpenMenu(squadCustomizeUI, squadSelectUI);
        Town.menuLayer = 2;
        nameInput.text = squadActive.squadName;

        // Artifacts
        a = squadActive.artifacts.Count > 0
            ? squadActive.artifacts[0]
            : null;
        Master.CloseMenu(artifactsPanel.gameObject, unitsMenu);
        List<Artifact> artifacts
            = Master.data.artifacts;
        artifactsText.transform.parent.gameObject.SetActive
            (artifactRequirements.RequirementsMet());
        if (artifactRequirements.RequirementsMet())
        {
            artifactsText.text = "View Artifacts";
            artifactButtons.Clear();
            List<GameObject> newButtons
                = artifactsPanel.Populate(artifacts.Count);
            ArtifactButton newButton;
            for (int a = 0; a < artifacts.Count; a++)
            {
                newButton = newButtons[a].GetComponent<ArtifactButton>();
                newButton.type = ArtifactButton.ButtonType.SquadCustomize;
                newButton.manager = gameObject;
                newButton.artifact = artifacts[a];
                newButton.GetComponent<Button>().interactable
                    = !squadActive.artifacts.Contains(newButton.artifact);
                newButton.colour = squadActive.colour;
                artifactButtons.Add(newButton);
            }
        }

        // Line panels
        Line line = new Line();
        line.units = new List<Unit>();
        foreach (Line l in squadActive.units)
            line.units.Add(l.units[0]);
        noLineupButtons.LoadLine(line);

        // TODO: Add back when line upgrade is added.
        /*for (int u = 0; u < lineupButtons.Count; u++)
            lineupButtons[u].LoadLine
                (u < squadActive.units.Count
                ? squadActive.units[u]
                : null);*/

        unitOptions.UpdateUnitOptions("basic", squadActive.colour);
        StartCoroutine(FindFirstObjectByType<DialogueScene>()
            .ExecuteScenes(events));
    }

    public void SquadSelected(int squadIndex)
    {
        squadActive = squads[squadIndex];
        StartCustomize();
    }

    public void ToggleArtifacts()
    {
        if (unitsMenu.activeSelf)
        {
            Master.OpenMenu(artifactsPanel.gameObject, unitsMenu);
            artifactsText.text = "View Units";
        }
        else
        {
            Master.CloseMenu(artifactsPanel.gameObject, unitsMenu);
            artifactsText.text = "View Artifacts";
        }
    }

    public void SelectArtifact(Artifact artifact)
    {
        a = artifact;
        foreach (ArtifactButton button in artifactButtons)
            button.GetComponent<Button>().interactable
                = a != button.artifact;
    }

    public int CheckValidity()
    {
        /// <summary>Returns an integer code based on the validity of the current squad setup.
        /// 0: The squad setup is valid.
        /// 1: Less than three lines are in use.
        /// 2: Three or more lines are in use, but there is more than two of the same unit.</summary>

        Dictionary<Unit, int> unitQuantity = new Dictionary<Unit, int>();
        int activeLines = 0;
        Line line;

        line = noLineupButtons.GenerateLine();
        if (line != null)
        {
            foreach (Unit u in line.units)
            {
                activeLines++;
                if (!unitQuantity.ContainsKey(u))
                    unitQuantity[u] = 1;
                else
                {
                    unitQuantity[u]++;
                    if (unitQuantity[u] > 2)
                        return 2;
                }
            }
        }

        // TODO: Add back when line upgrade is added.
        /*foreach (LineupCustomize l in lineupButtons)
        {
            line = l.GenerateLine();
            if (line != null)
            {
                activeLines++;
                foreach (Unit u in line.units)
                {
                    if (!unitQuantity.ContainsKey(u))
                        unitQuantity[u] = 1;
                    else
                    {
                        unitQuantity[u]++;
                        if (unitQuantity[u] > 2)
                            return 2;
                    }
                }
            }
        }*/

        return (activeLines < 3) ? 1 : 0;
    }

    public void ThrowError(string message)
    {
        errorText.text = message;
        CancelInvoke("ResetError");
        Invoke("ResetError", 5);
    }
    public void ResetError()
    {
        errorText.text = "";
    }

    public void SaveChanges()
    {
        /// <summary>Check the validity of the squad being customized, and if it's valid, save the changes.</summary>

        switch (CheckValidity())
        {
            case 0:
                squadActive.units.Clear();
                if (nameInput.text != "")
                    squadActive.squadName = nameInput.text;
                Line line;
                foreach (Unit u in noLineupButtons.GenerateLine().units)
                {
                    line = new Line();
                    line.units = new List<Unit> { u };
                    squadActive.units.Add(line);
                }
                // TODO: Add back when line upgrade is added.
                /*foreach (LineupCustomize line in lineupButtons)
                    squadActive.units.Add(line.GenerateLine());*/
                while (squadActive.units.Contains(null))
                    squadActive.units.Remove(null);
                squadActive.artifacts.Clear();
                if (a != null)
                    squadActive.artifacts.Add(a);
                Master.Save();
                EndCustomize();
                break;
            case 1:
                ThrowError(notEnoughUnits);
                break;
            case 2:
                ThrowError(tooManyDuplicates);
                break;
            default:
                break;
        }
    }

    public void EndCustomize()
    {
        ///<summary>End the customization process and return to the select squad menu.</summary>

        squadActive = null;
        ResetError();
        Master.CloseMenu(squadCustomizeUI, squadSelectUI);
        Town.menuLayer = 1;
        UpdateSquadButtons();
    }

    public void CloseMenu()
    {
        gameObject.SetActive(false);
        Town.menuLayer = 0;
    }

    public void SelectCollection(int index)
    {
        unitOptions.UpdateUnitOptions
            (unitOptions.collections[index],
            squadActive.colour);
    }

    public void UnitHoverEnter(Unit unit)
    {
        UpdateUnitDescriptions(unit);
    }
    public void UnitHoverEnter(ArtifactButton artifact)
    {
        UpdateArtifactDescriptions(artifact);
    }

    public void UnitHoverExit()
    {
        unitDescription = "";
        unitKeywords = "";
    }
}