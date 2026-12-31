using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class Battle : MonoBehaviour
{
    /// <summary>
    /// Manages the battles.
    /// </summary>

    // Global variables.
    public static bool inBattle = false;
    public static Dictionary<Cause.CauseType, Dictionary<Effect.EffectType, List<Ability>>> fighterAbilities
        = new Dictionary<Cause.CauseType, Dictionary<Effect.EffectType, List<Ability>>>();
    public static List<Trigger> activeTriggers = new List<Trigger>(),
        pendingTriggers = new List<Trigger>(),
        turnTriggers = new List<Trigger>();
    public static Squad leftSide, rightSide;
    public static Fighter leftArtifact, rightArtifact;
    public static int leftForgeCounters, rightForgeCounters;
    public static List<ArtifactUse> artifactUses = new List<ArtifactUse>();
    public static int bountyAbilities = 0, bountiesGone = 0;
    public static float cameraShake;

    // Serialized variables for the editor.
    [Header("Battle")]
    public BattleSettings settings;
    [SerializeField] protected GameObject fighter;
    [FormerlySerializedAs("damageMarker"), SerializeField] protected GameObject flyingText;
    [SerializeField] GameObject buffMarker;
    [SerializeField] GameObject paintParticle, shellParticle;
    [SerializeField] Fighter leftArtifactHolder, rightArtifactHolder;
    [Header("Audio")]
    [SerializeField] protected GameObject damageAudioBit;
    [SerializeField] AudioClip summonSound,
        chargeSound;
    [SerializeField, Tooltip("Sounds to play based on total damage dealt, in descending order")] protected AudioClip[] damageSounds;
    [SerializeField, Tooltip("The minimum damage for the corresponding sounds, in descending order")] int[] damageMinimums;
    [Header("Interface")]
    [SerializeField] DialogueScene dialoguePanel;
    [SerializeField] List<DialogueEvent> events;
    [FormerlySerializedAs("leftMoney"), SerializeField] protected TMP_Text leftPaintText;
    [FormerlySerializedAs("rightMoney"), SerializeField] protected TMP_Text rightPaintText;
    [SerializeField, FormerlySerializedAs("leftArtifactPointText")] TMP_Text forgeCounterText;
    [SerializeField] TMP_Text artifactDesc;
    [SerializeField] ScrollPanel artifactPanel;
    [SerializeField] GameObject abilityDesc;
    [SerializeField] UnitDisplay leftAbilityUnit, rightAbilityUnit;
    [SerializeField] float camShakeIntensity = 0.025f;
    [SerializeField] float camShakeTime = 1;
    [Header("Outcome")]
    [SerializeField] SquadSelect squadSelect;

    // Miscellaneous variables.
    // -2 = Undecided; -1 = Right Wins; 0 = Draw; 1 = Left Wins
    protected int outcome;
    protected int rightPaintInit;
    int triggersActive = 0;
    float totalShake = 0;
    float modShake;
    [HideInInspector] public List<Lane> lanes = new List<Lane>();
    protected AudioSource source;
    Vector3 cameraPos, randomShake;
    Animator artifactAnimator;
    List<ArtifactButton> artifactButtons = new List<ArtifactButton>();
    List<int> enemyCooldowns = new List<int>();

    //Start is called before the first frame update.
    void Start()
    {
        // Artifacts
        artifactAnimator = artifactPanel.GetComponent<Animator>();
        leftArtifact = leftArtifactHolder;
        leftArtifact.isLeft = true;
        leftArtifact.isArtifact = true;
        leftArtifact.ChangeUnit
            (Master.data.character, canBeBig: true);

        rightArtifact = rightArtifactHolder;
        rightArtifact.isLeft = false;
        rightArtifact.isArtifact = true;
        rightArtifact.ChangeUnit
            (Master.battleSelected.opponentDisplay, canBeBig: true);

        Particle.paintDepth = 0;
        source = GetComponent<AudioSource>();
        source.volume = Master.data.sfxVolume;
        cameraPos = Camera.main.transform.position;
    }

    //Update is called once per frame.
    void Update()
    {
        if (inBattle)
        {
            // Display paint and artifact points.
            leftPaintText.text = $"${leftSide.paint}";
            rightPaintText.text = $"${rightSide.paint}";

            artifactAnimator.speed = Master.data.battleSpeed;
            if (artifactButtons.Count > 0)
                forgeCounterText.text = $"{leftForgeCounters}F";

            // Shake the camera.
            totalShake = Mathf.Max(totalShake, cameraShake);
            randomShake = new Vector3
                (UnityEngine.Random.value - 0.5f,
                UnityEngine.Random.value - 0.5f);
            randomShake *= cameraShake * camShakeIntensity;
            Camera.main.transform.position = cameraPos + randomShake;
            if (cameraShake > 0)
            {
                modShake = totalShake
                    * Time.deltaTime
                    * Master.data.battleSpeed;
                cameraShake -= modShake / camShakeTime;
                cameraShake = Mathf.Max(cameraShake, 0);
            }
            else
                totalShake = 0;
        }
    }

    public void UseRightArtifact(ArtifactUse artifact)
    {
        if (artifact.uses > 0
            && artifact.cooldown <= 0
            && rightForgeCounters >= artifact.artifact.valuePerUse)
        {
            TriggerAbilities
                (Cause.CauseType.Artifact, null, rightArtifact, artifact.abilityIndex);
            artifact.uses--;
            artifact.cooldown = 3;
            rightForgeCounters -= artifact.artifact.valuePerUse;
        }
    }

    public void ArtifactAI()
    {
        /// <summary>
        /// Determine how many times for the opponent to use each artifact for each of their squads.
        /// </summary>

        int tempCounters = Master.battleSelected.forgeCounters;
        List<ArtifactUse> tempArtifacts = new List<ArtifactUse>();

        // Distribute the given counters among the listed artifacts.
        void Distribute(int counters, List<ArtifactUse> artifacts)
        {
            while (counters > 0)
            {
                tempArtifacts.Clear();
                foreach (ArtifactUse a in artifacts)
                    if (a.artifact.valuePerUse <= counters)
                        tempArtifacts.Add(a);
                if (tempArtifacts.Count == 0)
                    counters = 0;
                else
                {
                    print(tempArtifacts.Count);
                    ArtifactUse artifact = tempArtifacts
                        [UnityEngine.Random.Range(0, tempArtifacts.Count)];
                    artifact.uses++;
                    counters -= artifact.artifact.valuePerUse;
                    tempCounters -= artifact.artifact.valuePerUse;
                }
            }
        }

        artifactUses.Clear();
        foreach (SquadStatus squad in squadSelect.rightSquads)
            foreach (Artifact a in squad.squad.artifacts)
                artifactUses.Add(new ArtifactUse(squad.squad, a));

        // Distribute forge counters evenly between each squad if applicable.
        if (UnityEngine.Random.value > Master.battleSelected.crazyArtifacts)
        {
            int countersPerSquad = tempCounters / squadSelect.rightSquads.Count;
            List<ArtifactUse> squadArtifacts = new List<ArtifactUse>();
            foreach (SquadStatus squad in squadSelect.rightSquads)
            {
                squadArtifacts.Clear();
                foreach (ArtifactUse a in artifactUses)
                    if (a.squad == squad.squad)
                        squadArtifacts.Add(a);
                Distribute(countersPerSquad, squadArtifacts);
            }
        }
        Distribute(tempCounters, artifactUses);
    }

    public void StartBattle()
    {
        inBattle = true;
        outcome = -2;
        cameraShake = 0;
        StarChallenges.tempScore.Reset();
        leftSide.paint = Master.GetSquadSize();
        if (!Master.FinishedTutorial())
            leftSide.paint += leftSide.paint / 5;
        rightPaintInit = rightSide.paint;
        if (rightSide.isBoss)
            rightSide.paint += rightSide.paint / 10;

        // Abilities and triggers
        fighterAbilities.Clear();
        foreach (Cause.CauseType cause in Master.abilityCauses)
        {
            fighterAbilities.Add
                (cause,
                new Dictionary<Effect.EffectType, List<Ability>>());
            foreach (Effect.EffectType effect in Master.abilityEffects)
                fighterAbilities[cause].Add
                    (effect,
                    new List<Ability>());
        }

        activeTriggers.Clear();
        pendingTriggers.Clear();
        turnTriggers.Clear();
        lanes.Clear();
        Lane newLane;
        for (int l = 0; l < settings.lanes; l++)
        {
            newLane = new Lane();
            newLane.posY = settings.lanes - 2 * (l + 1);
            lanes.Add(newLane);
        }

        // Artifact buttons
        leftArtifact.ChangeUnit(null, leftSide.colour, true);
        leftArtifact.abilities.Clear();
        artifactButtons.Clear();
        List<Artifact> artifacts = leftSide.artifacts;
        foreach (GameObject newObject in artifactPanel.Populate(artifacts.Count))
            artifactButtons.Add(newObject.GetComponent<ArtifactButton>());
        for (int a = 0; a < artifacts.Count; a++)
        {
            artifactButtons[a].type = ArtifactButton.ButtonType.Battle;
            artifactButtons[a].artifact = artifacts[a];
            artifactButtons[a].manager = gameObject;
            artifactButtons[a].index = a;
            leftArtifact.AddAbility(artifacts[a].ability);
            forgeCounterText.gameObject.SetActive(true);
        }
        artifactAnimator.SetTrigger("scale");

        // Enemy artifacts
        int index = 0;
        rightArtifact.ChangeUnit(null, rightSide.colour, true);
        rightArtifact.abilities.Clear();
        foreach (ArtifactUse use in artifactUses)
        {
            if (use.squad == rightSide)
            {
                rightArtifact.AddAbility(use.artifact.ability);
                use.cooldown = 0;
                use.abilityIndex = index++;
                UseRightArtifact(use);
            }
        }

        StartCoroutine(BattleFlow());
    }

    List<Fighter> SummonFighters
        (Lane lane,
        bool isLeft,
        Line units,
        int index = 99,
        bool chargeMoney = true,
        float laneCenter = 0)
    {
        /// <summary>Summon the given line of fighters.</summary>
        /// <param name="lane">The lane in which to summon the fighters.</param>
        /// <param name="isLeft">Whether the fighters are on the left or the right.</param>
        /// <param name="units">The line of units to summon.</param>
        /// <param name="index">The location within the lane to summon the fighters at. If set higher than the pre-existing number of fighters, the new ones will be summoned at the end.</param>
        /// <param name="chargeMoney">If set to false, no money will be charged. Do this for summon abilities.</param>
        /// <param name="laneCenter">The x-position of the center of the lane where the two sides clash.</param>
        /// <returns>A list of the summoned fighters.</returns>

        List<Fighter> summoned = new List<Fighter>();
        if (units != null)
        {
            Fighter newFighter;
            Vector3 spawnPoint;
            foreach (Unit u in units.units)
            {
                // Summon on the left side.
                if (isLeft)
                {
                    index = Mathf.Min(index, lane.left.Count);
                    spawnPoint = new Vector3
                        (laneCenter - 1 - 2 * index,
                        lane.posY);
                    newFighter = Instantiate
                        (fighter,
                        spawnPoint + Vector3.left * 15,
                        Quaternion.identity)
                        .GetComponent<Fighter>();
                    newFighter.ChangeUnit(u, leftSide.colour, true);
                    foreach (Ability a in newFighter.unit.abilities)
                        newFighter.AddAbility(a);
                    lane.left.Insert(index, newFighter.gameObject);
                }
                // Summon on the right side.
                else
                {
                    index = Mathf.Min(index, lane.right.Count);
                    spawnPoint = new Vector3
                        (laneCenter + 1 + 2 * index,
                        lane.posY);
                    newFighter = Instantiate
                        (fighter,
                        spawnPoint + Vector3.right * 15,
                        Quaternion.identity)
                        .GetComponent<Fighter>();
                    newFighter.ChangeUnit(u, rightSide.colour, true);
                    newFighter.SwitchSides();
                    foreach (Ability a in newFighter.unit.abilities)
                        newFighter.AddAbility(a);
                    lane.right.Insert(index, newFighter.gameObject);
                }
                // Increase the index to ensure that the fighters are placed in the right order.
                index++;

                // Set the variables for the new fighter.
                Fighter comp = newFighter.GetComponent<Fighter>();
                summoned.Add(comp);
                //comp.health = u.health;
                //comp.attack = u.attack;
                comp.NewPos(spawnPoint);
            }

            // Charge money if applicable.
            if (chargeMoney)
            {
                if (isLeft)
                    leftSide.paint -= units.TotalPrice();
                else
                    rightSide.paint -= units.TotalPrice();
            }
        }
        return summoned;
    }

    void PlaySound
        (AudioClip sound,
        bool pitchVaries = false,
        float pitchBase = 1)
    {
        /// <summary>Play an audio clip.</summary>
        /// <param name="sound">The audio clip to play.</param>
        /// <param name="pitchVaries">If set to true, the pitch of the sound will vary randomly.</param>
        /// <param name="pitchBase">The default pitch of the sound. If pitchVaries is set to true, this is also the offset for randomization.</param>

        source.pitch = pitchBase;
        if (pitchVaries)
            source.pitch *= UnityEngine.Random.value / 2 + 0.75f;
        source.PlayOneShot(sound);
    }
    void PlayDamageSound()
    {
        /// <summary>Play a damage sound that varies depending on how much damage was dealt.</summary>

        for (int n = 0; n < damageSounds.Length; n++)
        {
            if (cameraShake >= damageMinimums[n])
            {
                AudioSource newSound = Instantiate(damageAudioBit)
                    .GetComponent<AudioSource>();
                newSound.clip = damageSounds[n];
                newSound.volume = Master.data.sfxVolume;
                newSound.Play();
                return;
            }
        }
    }

    public Location GetLocation(Fighter f)
    {
        /// <summary>Retrieves and returns a Location class instance corresponding to the given fighter's location.</summary>
        /// <param name="f">The fighter to locate.</param>

        GameObject obj = f.gameObject;
        Location result = new Location();

        // If the fighter is an artifact holder.
        if (f.isArtifact)
        {
            result.isLeft = f.isLeft;
            result.lane = 0;
            result.index = 0;
            return result;
        }
            
        // Search each lane.
        for (int lane = 0; lane < lanes.Count; lane++)
        {
            // Search the left side.
            for
                (int index = 0;
                index < lanes[lane].left.Count;
                index++)
            {
                if (lanes[lane].left[index] == obj)
                {
                    result.isLeft = true;
                    result.lane = lane;
                    result.index = index;
                    return result;
                }
            }
            // Search the right side.
            for
                (int index = 0;
                index < lanes[lane].right.Count;
                index++)
            {
                if (lanes[lane].right[index] == obj)
                {
                    result.isLeft = false;
                    result.lane = lane;
                    result.index = index;
                    return result;
                }
            }
        }
        return null;
    }

    public Fighter GetFighter(Location location)
    {
        /// <summary>Returns the fighter at the given location.</summary>
        /// <param name="location">The location of the fighter.</param>

        if (location.isLeft)
            if (lanes[location.lane].left.Count > location.index)
                return lanes[location.lane]
                    .left[location.index]
                    .GetComponent<Fighter>();
        if (lanes[location.lane].right.Count > location.index)
            return lanes[location.lane]
                .right[location.index]
                .GetComponent<Fighter>();
        return null;
    }

    public List<Fighter> AllFighters()
    {
        /// <summary>Compiles and returns a list of all fighters in battle.</summary>

        List<Fighter> result = new List<Fighter>();
        foreach (Lane l in lanes)
        {
            foreach (GameObject f in l.left)
                result.Add(f.GetComponent<Fighter>());
            foreach (GameObject f in l.right)
                result.Add(f.GetComponent<Fighter>());
        }
        return result;
    }

    public void CreateParticle
        (GameObject obj,
        Fighter source,
        Fighter target,
        float size = 0,
        Vector3 offset = new Vector3(),
        bool delay = true)
    {
        Particle particle = Instantiate
            (obj,
            target.transform.position + offset,
            Quaternion.identity)
            .GetComponent<Particle>();
        if (size > 0)
        {
            particle.size = size;
            particle.spawnCount = Mathf.CeilToInt(size);
        }
        particle.flipX = !source.isLeft;
        particle.baseColor = target.colour.physicalColour;
        particle.offColor = source.colour.physicalColour;
        particle.startPos = source.transform.position + offset;
        particle.endPos = target.transform.position + offset;

        if (delay)
        {
            particle.gameObject.SetActive(false);
            target.markers.Add(particle.gameObject);
        }
    }

    public void CreateBuffMarker
        (Fighter location,
        string text = "",
        int health = 0,
        int attack = 0,
        bool isLeft = true,
        bool delay = true)
    {
        BuffMarker marker = Instantiate
            (buffMarker,
            location.transform.position,
            Quaternion.identity)
            .GetComponent<BuffMarker>();
        marker.free = text;
        marker.health = health;
        marker.attack = attack;
        if (!isLeft)
            marker.SwitchSides();

        if (delay)
        {
            marker.gameObject.SetActive(false);
            location.markers.Add(marker.gameObject);
        }
    }

    public void DealDamage
        (Fighter source,
        Fighter target,
        int damage,
        bool tooFast = false)
    {
        /// <summary>Deal damage from one fighter to another based on their stats.</summary>
        /// <param name="source">The fighter dealing damage.</param>
        /// <param name="target">The righter receiving the damage.</param>
        /// <param name="damage">The amount of damage to deal.</param>
        /// <param name="tooFast">Whether or not the target is Fast and already killed the source.</param>

        bool isCritical = false;
        int multi = tooFast ? 0 : 1;

        // Check for critical hits.
        float advantage = source.colour.Advantage(target.colour);
        if (UnityEngine.Random.value <= advantage / 2f
            || source.OverrideAdvantage() > target.OverrideAdvantage())
        {
            multi++;
            if (source.isLeft)
                StarChallenges.tempScore.criticals++;
            isCritical = true;
        }

        // Check for Agile.
        if (!source.antiAgile)
        {
            for (int n = multi; n > 0; n--)
            {
                if (UnityEngine.Random.value * (target.agile + 1) > 1)
                {
                    CreateBuffMarker(target, "DODGED");
                    multi--;
                }
            }
        }


        // Check for Block.
        if (!source.antiBlock)
        {
            while (multi > 0 && target.block > 0)
            {
                CreateBuffMarker(target, "BLOCKED");
                multi--;
                target.block--;
                CreateParticle
                    (shellParticle,
                    source,
                    target,
                    Math.Min(damage, 5));
                TriggerAbilities(Cause.CauseType.Block, source, target);

                if (target.isLeft)
                    StarChallenges.tempScore.blocks++;
            }
        }

        // Check for Armor.
        bool deflect = multi > 0;
        damage *= multi;
        for (int n = 0; n < target.armor; n++)
        {
            CreateParticle
                (shellParticle,
                source,
                target,
                Math.Min(damage, 5));
        }
        damage -= target.armor;

        // Deal damage.
        if (damage > 0)
        {

            target.health -= damage;
            target.cameraShake += damage;

            // Check for Persist.
            if (target.health <= 0 && target.persist > 0)
            {
                if (UnityEngine.Random.value <= 0.5f)
                {
                    target.health += target.persist;
                    CreateBuffMarker(target, "PERSIST");
                    CreateBuffMarker(target, "", target.persist, 0, target.isLeft);
                }
                target.persist = 0;
            }

            if (target.health > 0)
                TriggerAbilities(Cause.CauseType.Nonlethal,
                    source.isArtifact ? null : source,
                    target);
            else
            {
                TriggerAbilities(Cause.CauseType.Death,
                    source.isArtifact ? null : source,
                    target);
            }

            // Create a damage marker.
            GameObject marker = Instantiate
                (flyingText,
                target.transform.position,
                Quaternion.identity);
            marker.GetComponent<FlyingText>().value = damage;
            marker.GetComponent<FlyingText>().isCritical = isCritical;
            marker.SetActive(false);
            target.markers.Add(marker);

            if (source.colour.createPaint
                && target.colour.createPaint)
                CreateParticle
                    (paintParticle,
                    source,
                    target,
                    Math.Min(damage, 5));

            // Miscellaneous
            if (source.isLeft)
                StarChallenges.tempScore.damageDealt += damage;
        }
        else if (deflect)
            CreateBuffMarker(target, "DEFLECTED");
        else if (tooFast)
            CreateBuffMarker(target, "FAST");
    }

    public void Fight(Fighter left, Fighter right)
    {
        /// <summary>Cause two fighters to fight each other.</summary>
        /// <param name="left">The fighter on the left.</param>
        /// <param name="right">The fighter on the right.</param>

        // Swap parameters for simpler computation with Fast.
        if (right.fast && !left.fast)
        {
            Fight(right, left);
            return;
        }

        if (left.isAttacking)
            DealDamage(left, right, left.attack);

        if (right.isAttacking)
            DealDamage(right, left, right.attack,
                left.fast && !right.fast && right.health <= 0);

        left.UpdateDisplayStats();
        right.UpdateDisplayStats();
    }

    public class Lane
    {
        /// <summary>
        /// Represents a single lane in battle.
        /// </summary>

        // Variables.
        public List<GameObject> left = new List<GameObject>();
        public List<GameObject> right = new List<GameObject>();
        public bool finished = false;
        public bool fighterRetreated = false;
        public float posY;

        public bool Fighting()
        {
            /// <summary>Returns whether or not there are fighters on both sides.</summary>

            return Mathf.Min(left.Count, right.Count) > 0;
        }

        public bool CanContinue(Battle battle)
        {
            /// <summary>Returns whether or not the lane is still fighting, or if it's not, more fighters can be summoned to continue fighting.</summary>
            /// <param name="battle">The battle in question.</param>

            return
                (left.Count > 0
                || leftSide.CanSummon(battle.settings.laneCapacity))
                && (right.Count > 0
                || rightSide.CanSummon(battle.settings.laneCapacity));
        }

        public int Retreat(bool isLeft, int index)
        {
            /// <summary>Remove the fighter at the given location from play.</summary>
            /// <param name="isLeft">Whether the fighter is on the left side or the right side.</param>
            /// <param name="index">The index of the fighter.</param>
            /// <returns>The amount of money refunded.</returns>

            Fighter f;
            if (isLeft)
            {
                f = left[index].GetComponent<Fighter>();
                left.RemoveAt(index);
            }
            else
            {
                f = right[index].GetComponent<Fighter>();
                right.RemoveAt(index);
            }

            // The refund is based on the proportion of the fighter's power to its original power.
            float currentValue = f.health + f.attack;
            float unitValue = f.unit.health + f.unit.attack;
            int money = Mathf.RoundToInt(currentValue
                / unitValue
                * f.unit.price);
            f.retreated = true;

            GameObject marker = Instantiate
                (FindFirstObjectByType<Battle>().flyingText,
                f.transform.position,
                Quaternion.identity);
            marker.GetComponent<FlyingText>().value = money;
            marker.GetComponent<FlyingText>().isPaint = true;
            f.RemoveFromBattle();
            return money;
        }

        public int RetreatAll(bool isLeft)
        {
            /// <summary>Retreat all fighters on a given side.</summary>
            /// <param name="isLeft">The side on which to retreat the fighters.</param>
            /// <returns>The total amount of money refunded.</returns>

            int money = 0;
            if (isLeft)
                for (int n = left.Count - 1; n >= 0; n--)
                    money += Retreat(true, n);
            else
                for (int n = right.Count - 1; n >= 0; n--)
                    money += Retreat(false, n);
            return money;
        }
    }

    IEnumerator BattleFlow()
    {
        /// <summary>The main flow of battle.</summary>

        // Summon the fighters, then undergo the battle loop.
        yield return StartCoroutine(SummonArmy(lanes));
        yield return StartCoroutine(dialoguePanel.ExecuteScenes(events));
        while (outcome < -1)
        {
            yield return StartCoroutine(Step());
            yield return StartCoroutine(Attack());
        }

        BattleScroll.main.SetPanel(true);
        artifactAnimator.SetTrigger("scale");

        // Updates SquadStatus with the outcome of the battle.
        foreach (SquadStatus squad in squadSelect.leftSquads)
            if (squad.squad == leftSide)
            {
                squad.outcome = outcome;
                if (outcome > 0)
                    StarChallenges.tempScore.roundsWon++;
            }
        foreach (SquadStatus squad in squadSelect.rightSquads)
            if (squad.squad == rightSide)
                squad.outcome = -outcome;

        if (outcome != 0)
            StartCoroutine(HighlightPaintText
                (outcome > 0 ? leftPaintText : rightPaintText));
        BattleScroll.main.Broadcast(outcome, false);
        yield return Master.SetTimer(2, false);

        if (outcome == 0)
            rightSide.paint = rightPaintInit;
        else
            StarChallenges.AddTempScore();

        SquadSelect.roundsDone++;
        squadSelect.NextRound();
        inBattle = false;
    }

    IEnumerator SummonArmy(List<Lane> lanes)
    {
        /// <summary>Summon as many fighters as possible in the given lanes and activate their summon abilities as needed.</summary>

        Lane laneWaiting;
        List<Fighter> summoned = new List<Fighter>(),
            pillagers = new List<Fighter>();
        bool ready = false;
        bool marching = false;
        while (!ready)
        {
            ready = true;

            // Choose and prioritize the lane with the smallest number of fighters.
            // Left side
            laneWaiting = null;
            foreach (Lane l in lanes)
            {
                if (leftSide.CanSummon(settings.laneCapacity - l.left.Count))
                {
                    ready = false;
                    if
                        (laneWaiting == null
                        || (l.left.Count < laneWaiting.left.Count))
                        laneWaiting = l;
                }
                else if (l.left.Count == 0)
                    foreach (GameObject f in l.right)
                        if (!pillagers.Contains(f.GetComponent<Fighter>()))
                            pillagers.Add(f.GetComponent<Fighter>());
            }
            if (laneWaiting != null)
            {
                if (laneWaiting.left.Count == 0)
                    foreach (GameObject f in laneWaiting.right)
                        pillagers.Add(f.GetComponent<Fighter>());
                foreach (Fighter f in SummonFighters
                    (laneWaiting,
                    true,
                    leftSide.RandomUnits(settings.laneCapacity - laneWaiting.left.Count)))
                    summoned.Add(f);
            }

            // Right side
            laneWaiting = null;
            foreach (Lane l in lanes)
            {
                if (rightSide.CanSummon(settings.laneCapacity - l.right.Count))
                {
                    ready = false;
                    if
                        (laneWaiting == null
                        || (l.right.Count < laneWaiting.right.Count))
                        laneWaiting = l;
                }
                else if (l.right.Count == 0)
                    foreach (GameObject f in l.left)
                        if (!pillagers.Contains(f.GetComponent<Fighter>()))
                            pillagers.Add(f.GetComponent<Fighter>());
            }
            if (laneWaiting != null)
            {
                if (laneWaiting.right.Count == 0)
                    foreach (GameObject f in laneWaiting.left)
                        pillagers.Add(f.GetComponent<Fighter>());
                foreach (Fighter f in SummonFighters
                    (laneWaiting,
                    false,
                    rightSide.RandomUnits(settings.laneCapacity - laneWaiting.right.Count)))
                    summoned.Add(f);
            }

            if (!marching && (summoned.Count > 0))
            {
                marching = true;
                PlaySound(summonSound);
            }
            yield return Master.SetTimer(0.2f);
        }

        // Select artifacts and activate summon/pillage abilities.
        if (lanes.Count > 0)
        {
            // Stop marching!
            yield return Master.SetTimer(1);
            source.Stop();
            yield return Master.SetTimer(1);

            foreach (Fighter f in summoned)
                TriggerAbilities
                    (Cause.CauseType.Summon,
                    null, f);
            foreach (Fighter f in pillagers)
                if (!summoned.Contains(f))
                    TriggerAbilities
                        (Cause.CauseType.Pillage,
                        null, f);
            if (pendingTriggers.Count > 0)
                yield return StartCoroutine(ActivateTriggers());
        }
    }

    public void TriggerAbilities
        (Cause.CauseType cause,
        Fighter causeSource,
        Fighter causeTarget,
        int artifactIndex = 0)
    {
        /// <summary>Check if a given action triggers any abilities and submit those abilities for activation.</summary>
        /// <param name="cause">The type of action in question.</param>
        /// <param name="causeSource">The source of the action.</param>
        /// <param name="causeTarget">The target of the action.</param>

        List<Fighter> sources, targets;
        Trigger newTrigger;

        // Add the artifact ability if it is an artifact.
        if (causeTarget && causeTarget.isArtifact)
        {
            newTrigger = new Trigger();
            newTrigger.ability = causeTarget.abilities[artifactIndex];
            newTrigger.causeSource = null;
            newTrigger.causeTarget = causeTarget;
            pendingTriggers.Add(newTrigger);
            return;
        }

        // When the ability is not from an artifact.
        foreach (Effect.EffectType effect in Master.abilityEffects)
        {
            foreach (Ability ability in fighterAbilities[cause][effect])
            {
                if (!(cause == Cause.CauseType.Pillage
                    && ability.owner.hasPillaged))
                {
                    sources = ability.cause.source.SelectTargets
                        (this,
                        GetLocation(ability.owner));
                    targets = ability.cause.target.SelectTargets
                        (this,
                        GetLocation(ability.owner));
                    if
                        (sources.Contains(causeSource)
                        && targets.Contains(causeTarget))
                    {
                        newTrigger = new Trigger();
                        newTrigger.ability = ability;
                        newTrigger.causeSource = causeSource;
                        newTrigger.causeTarget = causeTarget;
                        pendingTriggers.Add(newTrigger);
                        if (cause == Cause.CauseType.Pillage)
                            ability.owner.hasPillaged = true;
                    }
                }
            }
        }
    }

    IEnumerator ActivateTriggers(bool aboutToRetreat = false)
    {
        /// <summary>Activate any abilities waiting to be activated and set sprite states accordingly.</summary>
        /// <param name="aboutToRetreat">Whether or not the fighters are about to retreat. If so, don't cleanup or check lanes.</param>

        List<Fighter> abilityFighters = new List<Fighter>();
        Unit unitTurn;
        Trigger trigger;

        while (pendingTriggers.Count > 0)
        {
            // Reference the triggers waiting to be activated and sort them based on the decided order of activation.
            pendingTriggers.Sort(Trigger.CompareTo);
            do
            {
                trigger = pendingTriggers[0];
                activeTriggers.Add(trigger);
                abilityFighters.Add(trigger.ability.owner);
                pendingTriggers.Remove(trigger);
            } while
            ((pendingTriggers.Count > 0)
            && (Trigger.CompareTo(trigger, pendingTriggers[0]) == 0)
            && !trigger.ability.owner.isArtifact);

            // Enable the ability description.
            cameraShake = 0;
            unitTurn = trigger.ability.owner.unit;
            abilityDesc.SetActive(true);
            abilityDesc.transform.GetChild(0).GetComponent<TMP_Text>().text = trigger.ability.description;
            leftAbilityUnit.ChangeUnit(unitTurn, "neutral");
            rightAbilityUnit.ChangeUnit(unitTurn, "neutral");
            foreach (Fighter f in abilityFighters)
            {
                if (f.isLeft)
                    leftAbilityUnit.gameObject.SetActive(true);
                else
                    rightAbilityUnit.gameObject.SetActive(true);
            }
            yield return Master.SetTimer(1);

            // Check if any trigger is able to activate.
            List<Trigger> triggersCantUse = new List<Trigger>();
            foreach (Trigger t in activeTriggers)
            {
                if (!t.CanUse(this))
                {
                    triggersCantUse.Add(t);
                    abilityFighters.Remove(trigger.ability.owner);
                }
            }
            foreach (Trigger t in triggersCantUse)
                activeTriggers.Remove(t);

            // Add ability triggers to Star Challenges.
            foreach (Trigger t in activeTriggers)
                if (t.ability.owner.isLeft
                    && !t.ability.owner.isArtifact)
                    StarChallenges.tempScore.abilityTriggers++;

            if (activeTriggers.Count > 0)
            {
                // Activate the ability animations.
                foreach (Trigger t in activeTriggers)
                    t.ability.owner.SetAnimation(UnitDisplay.AnimState.Ability);
                yield return Master.SetTimer(1);

                // Play audio and activate the triggers chosen from above.
                if (activeTriggers[0].ability.audio != null)
                    PlaySound(activeTriggers[0].ability.audio, true);
                foreach (Trigger t in activeTriggers)
                    if (!t.ability.owner.retreated)
                        StartCoroutine(ActivateEffects(t));
                while (triggersActive > 0)
                    yield return null;
                foreach (Fighter f in AllFighters())
                    f.UpdateDisplayStats();
                PlayDamageSound();
                yield return Master.SetTimer(1);

                // Set sprite states after the ability animations.
                foreach (Trigger t in activeTriggers)
                {
                    Fighter f = t.ability.owner;
                    if (f != null)
                    {
                        if (f.health <= 0)
                            f.SetAnimation(UnitDisplay.AnimState.Die);
                        else
                            f.SetAnimation();
                    }
                }
            }

            abilityFighters.Clear();
            activeTriggers.Clear();
            abilityDesc.SetActive(false);
            leftAbilityUnit.gameObject.SetActive(false);
            rightAbilityUnit.gameObject.SetActive(false);
        }
        if (!aboutToRetreat)
        {
            yield return StartCoroutine(Clean());
            yield return StartCoroutine(CheckLanes());
            foreach (Fighter f in AllFighters())
                f.hasPillaged = false;
        }
    }

    IEnumerator ActivateEffects(Trigger trigger)
    {
        ///<summary>Execute the effects of an ability.</summary>

        triggersActive++;
        Location loc = GetLocation(trigger.ability.owner);
        foreach (Effect effect in trigger.ability.effects)
        {
            List<Fighter> targets = effect.target.SelectTargets
                (this,
                loc,
                trigger.causeSource,
                trigger.causeTarget);

            switch (effect.type)
            {
                case Effect.EffectType.Summon:
                    List<Fighter> summoned = new List<Fighter>();
                    Location temp;
                    Lane laneTemp;
                    foreach (Fighter f in targets)
                    {
                        temp = GetLocation(f);
                        laneTemp = lanes[temp.lane];
                        if (temp.isLeft)
                        {
                            int summonIndex = Mathf.Min
                                (temp.index,
                                laneTemp.left.Count);
                            foreach (Fighter newF in SummonFighters
                                (laneTemp,
                                true,
                                effect.typeUnits,
                                summonIndex,
                                false))
                                summoned.Add(newF);
                            for
                                (int i = summonIndex + 1;
                                i < laneTemp.left.Count;
                                i++)
                            {
                                Vector3 summonPos = new Vector3
                                    (-1 - 2 * i,
                                    laneTemp.posY);
                                laneTemp
                                    .left[i]
                                    .GetComponent<Fighter>()
                                    .NewPos(summonPos, false);
                            }
                        }
                        else
                        {
                            int summonIndex = Mathf.Min
                                (temp.index,
                                laneTemp.right.Count);
                            foreach (Fighter newF in SummonFighters
                                (laneTemp,
                                false,
                                effect.typeUnits,
                                summonIndex,
                                false))
                                summoned.Add(newF);
                            for
                                (int i = summonIndex + 1;
                                i < laneTemp.right.Count;
                                i++)
                            {
                                Vector3 summonPos = new Vector3
                                    (1 + 2 * i,
                                    laneTemp.posY);
                                laneTemp
                                    .right[i]
                                    .GetComponent<Fighter>()
                                    .NewPos(summonPos, false);
                            }
                        }
                    }
                    foreach (Fighter f in summoned)
                        TriggerAbilities(Cause.CauseType.Summon,
                            trigger.ability.owner, f);
                    break;
                case Effect.EffectType.MoveFront:
                    foreach (Fighter f in targets)
                    {
                        Location targetLoc = GetLocation(f);
                        Lane lane = lanes[targetLoc.lane];
                        if (targetLoc.index > 0)
                        {
                            if (targetLoc.isLeft)
                            {
                                lane.left.Remove(f.gameObject);
                                lane.left.Insert(0, f.gameObject);
                                for
                                    (int i = 0;
                                    i < lane.left.Count;
                                    i++)
                                {
                                    Vector3 summonPos = new Vector3
                                        (-1 - 2 * i,
                                        lane.posY);
                                    lane
                                        .left[i]
                                        .GetComponent<Fighter>()
                                        .NewPos(summonPos, false);
                                }
                            }
                            else
                            {
                                lane.right.Remove(f.gameObject);
                                lane.right.Insert(0, f.gameObject);
                                for
                                    (int i = 0;
                                    i < lane.right.Count;
                                    i++)
                                {
                                    Vector3 summonPos = new Vector3
                                        (1 + 2 * i,
                                        lane.posY);
                                    lane
                                        .right[i]
                                        .GetComponent<Fighter>()
                                        .NewPos(summonPos, false);
                                }
                            }
                        }
                    }
                    break;
                case Effect.EffectType.Buff:
                    int healthGain = effect.typeInt1;
                    int attackGain = effect.typeInt2;
                    foreach (Fighter f in targets)
                    {
                        f.health += healthGain;
                        f.attack += attackGain;
                        if (f.health > 0 && f.state == UnitDisplay.AnimState.Die)
                            f.SetAnimation(overrideDeath: true);

                        CreateBuffMarker(f, "", healthGain, attackGain, f.isLeft);
                    }
                    break;
                case Effect.EffectType.Damage:
                    foreach (Fighter f in targets)
                        DealDamage
                            (trigger.ability.owner,
                            f,
                            effect.typeInt1);
                    break;
                case Effect.EffectType.GainPaint:
                    if (effect.forOpponent)
                        bountyAbilities++;
                    if (trigger.ability.owner.isLeft ^ effect.forOpponent)
                    {
                        leftSide.paint += effect.typeInt1;
                        StarChallenges.tempScore.paintGain += effect.typeInt1;
                    }
                    else
                        rightSide.paint += effect.typeInt1;

                    GameObject marker = Instantiate
                        (flyingText,
                        trigger.ability.owner.transform.position,
                        Quaternion.identity);
                    marker.GetComponent<FlyingText>().value = effect.typeInt1;
                    marker.GetComponent<FlyingText>().isPaint = true;
                    break;
                case Effect.EffectType.GiveTrait:
                    foreach (Fighter f in targets)
                    {
                        CreateBuffMarker(f, effect.typeStr.ToUpper());
                        switch (effect.typeStr)
                        {
                            case "block":
                                f.block += effect.typeInt1;
                                break;
                            default:
                                Debug.LogError($"Unknown trait {effect.typeStr}");
                                break;
                        }
                    }
                    break;
                case Effect.EffectType.Retreat:
                    foreach (Fighter f in targets)
                        if (!f.retreated)
                        {
                            Location l = GetLocation(f);
                            if (l.isLeft)
                                leftSide.paint += lanes[l.lane]
                                    .Retreat(true, l.index);
                            else
                                rightSide.paint += lanes[l.lane]
                                    .Retreat(false, l.index);
                            lanes[l.lane].fighterRetreated = true;
                        }
                    break;
                case Effect.EffectType.Bleach:
                    foreach (Fighter f in targets)
                    {
                        CreateBuffMarker(f, "BLEACHED");
                        f.bleached = true;
                        f.ChangeUnit(newColour: "neutral");
                    }
                    break;
                default:
                    Debug.LogError($"Unknown effect type {effect.type}");
                    break;
            }

            if (effect.createParticle != null)
            {
                foreach (Fighter f in targets)
                    CreateParticle
                        (effect.createParticle.gameObject,
                        trigger.ability.owner, f,
                        offset: Vector3.up * 0.5f,
                        delay: false);
                yield return StartCoroutine
                    (Master.SetTimer(effect.createParticle.animationTime));
            }
            else
                yield return null;
        }
        triggersActive--;
    }

    IEnumerator Step()
    {
        /// <summary>Refresh artifacts and activate any step abilities
        /// that the fighters may have, among other things.</summary>

        // Refresh artifacts.
        foreach (ArtifactButton button in artifactButtons)
            button.Cooldown();

        foreach (ArtifactUse use in artifactUses)
            if (use.squad == rightSide)
            {
                use.cooldown--;
                UseRightArtifact(use);
            }

        // Reset fighters' hasCombo values.
        foreach (Fighter f in AllFighters())
            f.hasCombo = false;

        // Trigger Step and Bonus abilities.
        TriggerAbilities(Cause.CauseType.Step, null, null);
        if (UnityEngine.Random.value <= 0.25f)
            TriggerAbilities(Cause.CauseType.Bonus, null, null);
        if (pendingTriggers.Count > 0)
            yield return StartCoroutine(ActivateTriggers());
    }

    IEnumerator Attack(bool isCombo = false)
    {
        /// <summary>The fighters fight each other in all lanes.</summary>

        Fighter leftFighter = null, rightFighter;
        bool laneFighting = false;
        if (!isCombo)
            StarChallenges.tempScore.attacks++;

        // Initial swing
        foreach (Lane l in lanes)
        {
            if (l.Fighting())
            {
                leftFighter = l.left[0].GetComponent<Fighter>();
                if (isCombo)
                    leftFighter.isAttacking = leftFighter.hasCombo;
                else if (!leftFighter.slow
                    || (UnityEngine.Random.value <= 0.5f))
                    leftFighter.isAttacking = true;
                else
                    CreateBuffMarker(leftFighter, "SLOW", delay: false);

                if (leftFighter.isAttacking)
                {
                    laneFighting = true;
                    if (isCombo)
                    {
                        CreateBuffMarker(leftFighter, "COMBO", delay: false);
                        leftFighter.hasCombo = false;
                    }
                    else
                        leftFighter.hasCombo = leftFighter.combo;

                    leftFighter.NewPos
                        (new Vector3(-0.5f, l.posY),
                        false,
                        true);
                    leftFighter.SetAnimation(UnitDisplay.AnimState.Attack);
                }

                rightFighter = l.right[0].GetComponent<Fighter>();
                if (isCombo)
                    rightFighter.isAttacking = rightFighter.hasCombo;
                else if (!rightFighter.slow
                    || (UnityEngine.Random.value <= 0.5f))
                    rightFighter.isAttacking = true;
                else
                    CreateBuffMarker(rightFighter, "SLOW", delay: false);

                if (rightFighter.isAttacking)
                {
                    laneFighting = true;
                    if (isCombo)
                    {
                        CreateBuffMarker(rightFighter, "COMBO", delay: false);
                        rightFighter.hasCombo = false;
                    }
                    else
                        rightFighter.hasCombo = rightFighter.combo;

                    rightFighter.NewPos
                        (new Vector3(0.5f, l.posY),
                        false,
                        true);
                    rightFighter.SetAnimation(UnitDisplay.AnimState.Attack);
                }
            }
        }

        // Fight
        if (laneFighting)
        {
            PlaySound(chargeSound);
            yield return Master.SetTimer(1);

            cameraShake = 0;
            foreach (Lane l in lanes)
            {
                if (l.Fighting())
                {
                    leftFighter = l.left[0].GetComponent<Fighter>();
                    rightFighter = l.right[0].GetComponent<Fighter>();
                    Fight(leftFighter, rightFighter);
                    leftFighter.isAttacking = false;
                    rightFighter.isAttacking = false;
                    leftFighter.NewPos
                        (new Vector3(-1, l.posY),
                        false);
                    rightFighter.NewPos
                        (new Vector3(1, l.posY),
                        false);
                }
            }
            PlayDamageSound();
            yield return Master.SetTimer(1);
        }

        // Reset animation
        foreach (Lane l in lanes)
        {
            if (l.Fighting())
            {
                l.left[0].GetComponent<Fighter>()
                    .SetAnimation();
                l.right[0].GetComponent<Fighter>()
                    .SetAnimation();
            }
        }

        yield return StartCoroutine(ActivateTriggers());
        if (!isCombo)
            yield return StartCoroutine(Attack(true));
    }

    IEnumerator Clean()
    {
        /// <summary>Dispose of dead fighters, relocate persisting ones, and summon more where needed.</summary>

        bool cleanup = false;
        GameObject obj;
        Fighter f;
        List<Lane> lanesDown = new List<Lane>();
        bool summonFighters = false;

        // Dispose of any dead fighters and relocate persisting fighters accordingly.
        foreach (Lane lane in lanes)
        {
            // Left side.
            for (int n = 0; n < lane.left.Count; n += 0)
            {
                obj = lane.left[n];
                f = obj.GetComponent<Fighter>();
                if (f.health <= 0)
                {
                    lane.left.Remove(obj);
                    f.RemoveFromBattle();
                    StarChallenges.tempScore.casualties++;
                    cleanup = true;
                }
                else
                {
                    f.SetAnimation();
                    f.NewPos(new Vector3(-1 - 2 * n, lane.posY));
                    if (lane.fighterRetreated)
                    {
                        cleanup = true;
                        lane.fighterRetreated = false;
                    }
                    n++;
                }
            }

            // Right side.
            for (int n = 0; n < lane.right.Count; n += 0)
            {
                obj = lane.right[n];
                f = obj.GetComponent<Fighter>();
                if (f.health <= 0)
                {
                    lane.right.Remove(obj);
                    f.RemoveFromBattle();
                    cleanup = true;
                }
                else
                {
                    f.SetAnimation();
                    f.NewPos(new Vector3(1 + 2 * n, lane.posY));
                    n++;
                }
            }

            // Check for any lanes that need more fighters.
            if (lane.CanContinue(this))
            {
                lanesDown.Add(lane);
                if (!lane.Fighting())
                    summonFighters = true;
            }
        }

        if (bountiesGone != bountyAbilities)
            Debug.LogError($"{bountyAbilities} Bounty abilities activated, {bountiesGone} Bounties cleaned.");
        bountiesGone = 0;
        bountyAbilities = 0;

        // Summon more fighters in any lanes that need it.
        if (summonFighters)
            yield return StartCoroutine(SummonArmy(lanesDown));
        else if (cleanup)
            yield return Master.SetTimer(2);
    }

    IEnumerator CheckLanes()
    {
        /// <summary>Retreat and get rid of lanes that can no longer continue, and decide the outcome of the battle when it's time.</summary>

        List<Lane> temp = new List<Lane>();
        IEnumerator TriggerPillages()
        {
            foreach (Lane l in temp)
            {
                foreach (GameObject f in l.left)
                    TriggerAbilities(Cause.CauseType.Pillage,
                        null, f.GetComponent<Fighter>());
                foreach (GameObject f in l.right)
                    TriggerAbilities(Cause.CauseType.Pillage,
                        null, f.GetComponent<Fighter>());
            }
            if (pendingTriggers.Count > 0)
                yield return StartCoroutine(ActivateTriggers(true));
        }

        // Retreat where lanes can no longer continue. If no more lanes can continue, then this will not apply to the last one.
        foreach (Lane l in lanes)
            if
                (!l.CanContinue(this)
                && (temp.Count < lanes.Count - 1))
                temp.Add(l);

        // Remove said lanes.
        yield return TriggerPillages();
        foreach (Lane l in temp)
        {
            leftSide.paint += l.RetreatAll(true);
            rightSide.paint += l.RetreatAll(false);
            lanes.Remove(l);
        }

        // Decide outcome when it's time.
        if (lanes.Count <= 0)
            outcome = 0;
        else if (lanes.Count == 1)
        {
            if (lanes[0].CanContinue(this))
            {
                if (!lanes[0].Fighting())
                {
                    temp.Clear();
                    temp.Add(lanes[0]);
                    yield return StartCoroutine(SummonArmy(lanes));
                }
            }
            else
            {
                temp.Clear();
                temp.Add(lanes[0]);
                yield return TriggerPillages();
                leftSide.paint += lanes[0].RetreatAll(true);
                rightSide.paint += lanes[0].RetreatAll(false);
                yield return Master.SetTimer(0.5f);
                if (leftSide.paint == rightSide.paint)
                    outcome = 0;
                else
                    outcome = (int)Mathf.Sign(leftSide.paint - rightSide.paint);
            }
        }
    }

    IEnumerator HighlightPaintText(TMP_Text text)
    {
        for (float lerp = 1; lerp > 0; lerp -= Time.deltaTime)
        {
            text.transform.localScale = Vector3.one * (1 + lerp);
            text.color = Color.Lerp(Color.white, Color.green, lerp);
            yield return null;
        }
        text.transform.localScale = Vector3.one;
        text.color = Color.white;
    }

    public void ArtifactHoverEnter(Artifact artifact)
    {
        artifactDesc.text = artifact.GetDescription();
        artifactDesc.transform.parent.gameObject.SetActive(true);
    }
    public void ArtifactHoverExit()
    {
        artifactDesc.text = "";
        artifactDesc.transform.parent.gameObject.SetActive(false);
    }
}

[Serializable]
public class Line
{
    /// <summary>
    /// Represents a line of fighter (not a lane) to be deployed into battle.
    /// </summary>

    // Variables.
    public List<Unit> units;

    public int TotalPrice(float percentPerUnit = 0.1f)
    {
        /// <summary>Returns the total cost to deploy the line.</summary>
        /// <param name="percentPerUnit">A percentage to add to the price for each fighter after the first. This serves as a trade-off for strategy.</param>

        //Each additional unit beyond the first increases the total price by the given percentage.
        float multiplier = percentPerUnit * (units.Count - 1);
        float total = 0;
        foreach (Unit u in units)
            total += u.price;
        return Mathf.FloorToInt(total * (multiplier + 1));
    }

    public float TotalWeight()
    {
        /// <summary>Returns the total probability weight of deploying this line.</summary>

        return 1 / (float)TotalPrice();
    }
}

public class Location
{
    /// <summary>
    /// Represents the location of a fighter in battle.
    /// </summary>

    // Variables.
    public bool isLeft;
    public int lane, index;

    public string GetString()
    {
        if (isLeft)
            return $"Left, {lane}-{index}";
        return $"Right, {lane}-{index}";
    }
}

public class ArtifactUse
{
    /// <summary>
    /// Represents an artifact owned by a specific enemy squad, along with its uses.
    /// </summary>

    public Squad squad;
    public Artifact artifact;
    public int uses, cooldown, abilityIndex;

    public ArtifactUse(Squad squad, Artifact artifact)
    {
        this.squad = squad;
        this.artifact = artifact;
        uses = 0;
        cooldown = 0;
        abilityIndex = -1;
    }
}