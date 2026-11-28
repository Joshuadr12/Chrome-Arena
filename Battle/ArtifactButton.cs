using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ArtifactButton : MonoBehaviour
{
    [SerializeField] GameObject infoObject;
    [SerializeField] TMP_Text headerText, requirementText,
        cooldownText;
    [SerializeField] Image image;
    [SerializeField] ParticleSystem particles;
    [Header("Forge"), SerializeField] GameObject priceObject;
    [SerializeField] Image colorImage;
    [SerializeField] TMP_Text colorText;

    [HideInInspector] public ButtonType type;
    [HideInInspector] public GameObject manager;
    [HideInInspector] public Artifact artifact;
    [HideInInspector] public string colour;
    [HideInInspector] public int index, price,
        cooldown = 0;
    [HideInInspector] public Button button;

    AudioSource audioSource;

    public enum ButtonType
    {
        None,
        SquadCustomize,
        Battle
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        headerText.text = artifact.name;
        image.sprite = artifact.sprite;

        switch (type)
        {
            case ButtonType.SquadCustomize:
                colour = SquadCustomize.squadActive.colour;
                requirementText.text = "";
                break;
            case ButtonType.Battle:
                colour = Battle.leftSide.colour;
                break;
            default:
                break;
        }

        image.material = Master.colours[colour].material;
        button = GetComponent<Button>();
        audioSource = GetComponent<AudioSource>();
        audioSource.volume = Master.data.sfxVolume;
    }

    // Update is called once per frame
    void Update()
    {
        if (type == ButtonType.Battle)
        {
            button.interactable = cooldown <= 0
                && Battle.leftArtifactPoints >= artifact.valuePerUse;

            if (Battle.leftArtifactPoints < artifact.valuePerUse)
            {
                requirementText.text = $"{Battle.leftArtifactPoints}A / {artifact.valuePerUse}A";
                requirementText.color = Color.red;
            }
            else
            {
                requirementText.text = $"{artifact.valuePerUse}A";
                requirementText.color = Color.black;
            }

        }
    }

    public void HoverEnter()
    {
        switch (type)
        {
            case ButtonType.SquadCustomize:
                manager.GetComponent<SquadCustomize>()
                    .UnitHoverEnter(this);
                break;
            case ButtonType.Battle:
                if (button.interactable)
                    manager.GetComponent<Battle>()
                        .ArtifactHoverEnter(artifact);
                break;
            default:
                break;
        }
    }
    public void HoverExit()
    {
        switch (type)
        {
            case ButtonType.SquadCustomize:
                manager.GetComponent<SquadCustomize>()
                    .UnitHoverExit();
                break;
            case ButtonType.Battle:
                manager.GetComponent<Battle>()
                    .ArtifactHoverExit();
                break;
            default:
                break;
        }
    }

    public void OnClick()
    {
        switch (type)
        {
            case ButtonType.SquadCustomize:
                manager.GetComponent<SquadCustomize>()
                    .SelectArtifact(artifact);
                break;
            case ButtonType.Battle:
                manager.GetComponent<Battle>()
                    .TriggerAbilities
                    (Cause.CauseType.Artifact, null,
                    Battle.leftArtifact, index);
                Battle.leftArtifactPoints -= artifact.valuePerUse;
                cooldown = 3;
                Master.OpenMenu(cooldownText.gameObject, infoObject);
                cooldownText.text = cooldown.ToString();
                HoverExit();

                audioSource.Play();
                particles.Play();
                break;
            default:
                break;
        }
    }

    public string GetDescription()
    {
        string result = $"{colour.FirstCharacterToUpper()} {artifact.name}";
        if (Master.data.events.Contains("first_purchase"))
            result += $", {artifact.valuePerUse}A per use";
        result += $"\n{artifact.GetDescription(false)}";
        return result;
    }

    public void Cooldown()
    {
        if (cooldown > 0)
        {
            cooldown--;
            if (cooldown <= 0)
            {
                Master.CloseMenu(cooldownText.gameObject, infoObject);
                Update();
            }
            else
                cooldownText.text = cooldown.ToString();
        }
    }
}