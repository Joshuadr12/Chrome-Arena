using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlayerData_0_3_5
{
    /// <summary>
    /// Stores player states for saving/loading.
    /// </summary>

    public string saveVersion = "0.3.5";
    public float battleSpeed, musicVolume, sfxVolume;
    public string character;
    public List<int> defaultSquads = new List<int>();
    public List<SquadData> squads = new List<SquadData>();
    public Dictionary<string, int> upgrades = new Dictionary<string, int>();
    public Dictionary<string, List<string>> units = new Dictionary<string, List<string>>();
    public List<string> artifacts = new List<string>();
    public Dictionary<string, int> stars = new Dictionary<string, int>();
    public List<string> events = new List<string>();
    public int level, starsLeftover,
        upgradePoints, researchPoints;

    public PlayerData_0_3_5() { }
    public PlayerData_0_3_5(Player player)
    {
        if (player == null)
            return;

        battleSpeed = player.battleSpeed;
        musicVolume = player.musicVolume;
        sfxVolume = player.sfxVolume;
        character = player.character.name;

        defaultSquads.Clear();
        foreach (int i in player.defaultSquads)
            defaultSquads.Add(i);

        upgrades.Clear();
        foreach (Player.UpgradeQuantity upgrade in player.upgrades)
            upgrades.Add(upgrade.upgradeId, upgrade.quantity);

        units.Clear();
        foreach (Player.UnitColours unit in player.units)
            units.Add(unit.unitName, unit.colours);

        artifacts.Clear();
        foreach (Artifact artifact in player.artifacts)
            artifacts.Add(artifact.name);

        stars.Clear();
        foreach (Player.BattleStars star in player.stars)
            stars.Add(star.battleId, star.stars);

        events.Clear();
        foreach (string e in player.events)
            events.Add(e);

        level = player.level;
        starsLeftover = player.starsLeftover;
        upgradePoints = player.upgradePoints;
        researchPoints = player.researchPoints;

        SquadData squad;
        squads.Clear();
        foreach (Squad s in player.squads)
        {
            squad = new SquadData(s.squadName, s.colour, new List<List<string>>(), new List<string>());

            List<string> newLine;
            foreach (Line line in s.units)
            {
                newLine = new List<string>();
                foreach (Unit unit in line.units)
                    newLine.Add(unit.name);
                squad.lines.Add(newLine);
            }
            foreach (Artifact artifact in s.artifacts)
                squad.artifacts.Add(artifact.name);

            squads.Add(squad);
        }
    }

    public PlayerData_0_3_5(PlayerData_0_3_3 oldData)
    {
        if (oldData == null)
            return;

        battleSpeed = oldData.battleSpeed;
        musicVolume = oldData.musicVolume;
        sfxVolume = oldData.sfxVolume;
        character = oldData.character;

        defaultSquads.Clear();
        foreach (int i in oldData.defaultSquads)
            defaultSquads.Add(i);

        squads.Clear();
        foreach (PlayerData_0_3_3.SquadData s in oldData.squads)
            squads.Add(new SquadData(s.title, s.colour, s.lines,
                new List<string>()));

        upgrades.Clear();
        foreach (string upgrade in oldData.upgrades.Keys)
            upgrades.Add(upgrade, oldData.upgrades[upgrade]);

        units.Clear();
        foreach (string unit in oldData.units.Keys)
            units.Add(unit, oldData.units[unit]);

        stars.Clear();
        foreach (string star in oldData.stars.Keys)
            stars.Add(star, oldData.stars[star]);

        events.Clear();
        foreach (string e in oldData.events)
            events.Add(e);

        level = oldData.level;
        starsLeftover = oldData.starsLeftover;
        upgradePoints = oldData.upgradePoints;
        researchPoints = oldData.researchPoints;
    }

    public PlayerData_0_3_5(PlayerData_0_3_2 oldData)
    {
        if (oldData == null)
            return;

        battleSpeed = oldData.battleSpeed;
        musicVolume = oldData.musicVolume;
        sfxVolume = oldData.sfxVolume;
        character = oldData.character;

        defaultSquads.Clear();
        foreach (int i in oldData.defaultSquads)
            defaultSquads.Add(i);

        squads.Clear();
        foreach (PlayerData_0_3_2.SquadData s in oldData.squads)
            squads.Add(new SquadData(s.title, s.colour, s.lines,
                new List<string> { s.artifact }));

        upgrades.Clear();
        foreach (string upgrade in oldData.upgrades.Keys)
            upgrades.Add(upgrade, oldData.upgrades[upgrade]);

        units.Clear();
        foreach (string unit in oldData.units.Keys)
            units.Add(unit, oldData.units[unit]);

        stars.Clear();
        foreach (string star in oldData.stars.Keys)
            stars.Add(star, oldData.stars[star]);

        events.Clear();
        foreach (string e in oldData.events)
            events.Add(e);

        level = oldData.level;
        starsLeftover = oldData.starsLeftover;
        upgradePoints = oldData.upgradePoints;
        researchPoints = oldData.researchPoints;
    }

    [Serializable]
    public class SquadData
    {
        public string title, colour;
        public List<List<string>> lines = new List<List<string>>();
        public List<string> artifacts = new List<string>();

        public SquadData(string title, string colour, List<List<string>> lines, List<string> artifacts)
        {
            this.title = title;
            this.colour = colour;
            this.lines = lines;
            this.artifacts = artifacts;
        }
    }
}