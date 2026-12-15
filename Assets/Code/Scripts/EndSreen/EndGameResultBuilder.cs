using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class EndGameResultBuilder
{
    public static EndGameResult BuildFrom(GameManager gm)
    {
        // Replace these with your actual GameManager getters
        int sheepClues    = gm.GetSheepClues();
        int weapons       = gm.GetWeapons();
        float tasks       = gm.GetTasks();
        bool foundBody    = gm.GetFoundBody();
        int routesDone    = gm.GetCompletedRoutes();
        int routesTotal   = gm.GetTotalRoutes();
        string awardIcons = gm.GetAwardIcons();
        float awardPts    = gm.GetAwardPoints();
        int correctVotes  = gm.GetCorrectVotes();
        int totalVoters   = gm.GetTotalVoters();
        bool votedRight   = gm.GetVotedCorrectly();

        // Point calculations
        float sheepCluePts   = sheepClues * 5f;
        float weaponPts      = weapons * 10f;
        float taskPts        = Mathf.Ceil(tasks * 5f);
        float bodyPts        = foundBody ? 15f : 0f;
        float routePts       = routesDone * 50f;
        float correctVotePts = correctVotes * 10f;
        float votePts        = votedRight ? 15f : 0f;

        float total = sheepCluePts + weaponPts + taskPts + bodyPts +
                      routePts + awardPts + correctVotePts + votePts;

        var rows = new List<StatRowData>
        {
            new() { Label = "Sheep clues",   Amount = sheepClues.ToString(),           Points = FormatNum(sheepCluePts) },
            new() { Label = "Weapons",       Amount = weapons.ToString(),              Points = FormatNum(weaponPts) },
            new() { Label = "Tasks",         Amount = FormatNum(tasks),                Points = FormatNum(taskPts) },
            new() { Label = "Body",          Amount = foundBody ? "1" : "0",           Points = FormatNum(bodyPts) },
            new() { Label = "Full routes",   Amount = $"{routesDone} / {routesTotal}", Points = FormatNum(routePts) },
            new() { Label = "Awards",        Amount = awardIcons,                      Points = FormatNum(awardPts) },
            new() { Label = "Correct votes", Amount = $"{correctVotes}/{totalVoters}", Points = FormatNum(correctVotePts) },
            new() { Label = "Vote",          Amount = votedRight ? "✓" : "X",          Points = FormatNum(votePts) }
        };

        return new EndGameResult
        {
            StatRows    = rows,
            TotalPoints = FormatNum(total),
            Players     = BuildPuppetsFrom(gm)
        };
    }

    private static List<PlayerPuppetData> BuildPuppetsFrom(GameManager gm)
    {
        List<PlayerPuppetData> list = new();
        // Populate from your GameManager's player list getter, e.g.:
        // foreach (var p in gm.GetPlayers())
        // {
        //     list.Add(new PlayerPuppetData
        //     {
        //         PlayerName   = p.Name,
        //         AppearanceId = p.AppearanceId,
        //         IsKiller     = p.IsKiller,
        //         WasVotedOut  = p.WasVotedOut
        //     });
        // }
        return list;
    }

    private static string FormatNum(float value) => value.ToString("0.#");
}
