using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using TMPro;

public class BattlePrep : MonoBehaviour
{
    /// <summary>
    /// Manages the battle prep menu when choosing squads for a battle.
    /// </summary>

    // Global variables.
    public static bool unfairMode = false;

    // Serialized variables for the editor.
    [SerializeField] List<Image> starHeader;
    [SerializeField] TMP_Text rulesText;
    [SerializeField] List<TMP_Dropdown> squadChoices;
    [SerializeField, Tooltip("Do not include the first star; it is always FREE.")] List<TMP_Text> starRequirements;
    [SerializeField] Toggle unfairToggle;
    [SerializeField] TMP_Text unfairAmount;
    [SerializeField] Button attackButton;
    [SerializeField] TMP_Text levelTitle;
    [SerializeField] List<UnitDisplay> enemyImages;
    [SerializeField] List<Image> artifactImages;
    [SerializeField] DialogueScene dialoguePanel;
    [SerializeField] List<DialogueEvent> events;

    // Miscellaneous variables.
    int index;
    SortingGroup displaySprite;
    List<string> squadsChosen = new List<string>(),
        allSquads = new List<string>();
    List<Unit> unitsFound = new List<Unit>();
    List<Artifact> artifactsFound = new List<Artifact>();

    public void SetupMenu()
    {
        /// <summary>Generate the battle prep menu in accordance with the selected level.</summary>

        rulesText.text = $"Squad Size: ${Master.battleSelected.squadSize}\n{Master.battleSelected.forgeCounters} forge counters";
        unfairMode = false;
        unfairAmount.text = $"${Master.battleSelected.unfairSquadSize}";

        // Configure the squad dropdowns.
        allSquads.Clear();
        foreach (Squad squad in Master.data.squads)
            allSquads.Add(squad.squadName);
        squadsChosen.Clear();
        foreach (int n in Master.data.defaultSquads)
            squadsChosen.Add(allSquads[n]);
        RenderSquads();

        // Display the enemy units.
        levelTitle.text = Master.battleSelected.battleName;
        unitsFound.Clear();
        FindEnemies(Master.battleSelected.mustHaves);
        FindEnemies(Master.battleSelected.extraSquads);
        index = 0;
        foreach (List<Unit> collection in Master.unitSets.Values)
            foreach (Unit unit in collection)
            {
                if
                    (unitsFound.Contains(unit)
                    && (index < enemyImages.Count))
                {
                    enemyImages[index].ChangeUnit(unit, "neutral", true);
                    enemyImages[index].gameObject.SetActive(true);
                    displaySprite = enemyImages[index]
                        .animator
                        .GetComponent<SortingGroup>();
                    displaySprite.sortingOrder += index;
                    index++;
                }
            }
        while (index < enemyImages.Count)
        {
            enemyImages[index].gameObject.SetActive(false);
            index++;
        }

        // Display the enemy artifacts.
        artifactsFound.Clear();
        foreach (Squad squad in Master.battleSelected.mustHaves)
            foreach (Artifact artifact in squad.artifacts)
                if (!artifactsFound.Contains(artifact))
                    artifactsFound.Add(artifact);
        foreach (Squad squad in Master.battleSelected.extraSquads)
            foreach (Artifact artifact in squad.artifacts)
                if (!artifactsFound.Contains(artifact))
                    artifactsFound.Add(artifact);

        index = 0;
        foreach (Artifact artifact in Master.artifacts)
            if
                (artifactsFound.Contains(artifact)
                && (index < artifactImages.Count))
            {
                artifactImages[index].gameObject.SetActive(true);
                artifactImages[index].sprite = artifact.sprite;
                index++;
            }
        while (index < artifactImages.Count)
        {
            artifactImages[index].gameObject.SetActive(false);
            index++;
        }

        // Display the star count and requirements.
        for (int i = 0; i < starHeader.Count; i++)
            starHeader[i].color = i < Master.GetStars()
                ? Master.goldColor
                : Color.black;
        starRequirements[0].text = $"FAIR: {Master.battleSelected.squadSize} squad size";
        starRequirements[1].text = $"UNFAIR: {Master.battleSelected.unfairSquadSize} squad size";
        starRequirements[2].text = Master
            .battleSelected
            .starChallenges
            .challenges[0]
            .GetDescription();
        starRequirements[3].text = Master
            .battleSelected
            .starChallenges
            .challenges[1]
            .GetDescription();

        StartCoroutine(dialoguePanel.ExecuteScenes(events));
    }

    void RenderSquads()
    {
        Master.RenderSquadDropdowns(squadChoices, squadsChosen);
    }

    public void MakeChoice(int choiceIndex)
    {
        /// <summary>Select the given button for the list of chosen squads.</summary>
        /// <param name="buttonIndex">The index of the button being selected.</param>

        TMP_Dropdown dropdown = squadChoices[choiceIndex];
        squadsChosen[choiceIndex] = dropdown.captionText.text;
        RenderSquads();
    }

    void FindEnemies(List<Squad> squads)
    {
        foreach (Squad squad in squads)
            foreach (Line line in squad.units)
                foreach (Unit u in line.units)
                    if (!unitsFound.Contains(u))
                        unitsFound.Add(u);
    }

    public void Go()
    {
        /// <summary>Initiate the battle.</summary>

        // Add chosen squads.
        Master.leftSquads.Clear();
        foreach (Squad s in Master.data.squads)
            if (squadsChosen.Contains(s.squadName))
                Master.leftSquads.Add(s);

        // Check for fair and unfair stars.
        unfairMode = unfairToggle.isOn;
        SquadSelect.fairStars = unfairMode ? 2 : 1;

        StartCoroutine(Master.GotoScene("Battle"));
    }
}