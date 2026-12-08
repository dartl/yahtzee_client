using System;
using System.Collections.Generic;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class MatchResultRow
    {
        public string Nickname;
        public int Score;
        public int MmrDelta;
        public bool IsLocal;
        public bool IsBot;
    }

    public static class MatchResultsBridge
    {
        public static IReadOnlyList<MatchResultRow> Rows { get; private set; } = Array.Empty<MatchResultRow>();
        private static string _headline;
        private static string _rematchLabel;

        // Defaults resolve lazily so the active locale is read at display time, not at type load.
        public static string Headline => string.IsNullOrWhiteSpace(_headline)
            ? GameText.Get("ui.results.headline")
            : _headline;
        public static bool CanRematch { get; private set; }
        public static string RematchLabel => string.IsNullOrWhiteSpace(_rematchLabel)
            ? GameText.Get("ui.results.rematch")
            : _rematchLabel;
        public static Action RematchAction { get; private set; }
        public static int PresentationId { get; private set; }

        public static void Present(
            IList<MatchResultRow> rows,
            string headline,
            bool canRematch,
            Action rematch = null,
            string rematchLabel = null)
        {
            Rows = rows != null ? new List<MatchResultRow>(rows) : new List<MatchResultRow>();
            _headline = string.IsNullOrWhiteSpace(headline) ? null : headline;
            CanRematch = canRematch;
            RematchAction = rematch;
            _rematchLabel = string.IsNullOrWhiteSpace(rematchLabel) ? null : rematchLabel;
            PresentationId++;
            MonetizationService.TryShowInterstitialAfterMatch();

            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.MatchResults);
        }

        public static void PresentFromStandings(
            Standing[] standings,
            int? localUserId,
            string reason,
            int[] winnerUserIds = null)
        {
            var rows = new List<MatchResultRow>();
            if (standings != null)
            {
                for (var index = 0; index < standings.Length; index++)
                {
                    var seat = standings[index];
                    if (seat == null)
                        continue;

                    rows.Add(new MatchResultRow
                    {
                        Nickname = string.IsNullOrWhiteSpace(seat.Nickname) ? (seat.IsBot ? GameText.Get("ui.common.bot") : GameText.Get("ui.gameplay.player_default")) : seat.Nickname,
                        Score = seat.FinalScore,
                        MmrDelta = seat.MmrDelta,
                        IsLocal = localUserId.HasValue && seat.UserId == localUserId,
                        IsBot = seat.IsBot
                    });
                }
            }

            var forfeitWin = false;
            if (localUserId.HasValue && winnerUserIds != null)
            {
                for (var index = 0; index < winnerUserIds.Length; index++)
                {
                    if (winnerUserIds[index] == localUserId.Value)
                    {
                        forfeitWin = true;
                        break;
                    }
                }
            }

            var isForfeit = reason == "forfeit";
            var isAbandoned = reason == "abandoned";
            if (isForfeit && forfeitWin)
            {
                rows.Sort((a, b) =>
                {
                    if (a.IsLocal != b.IsLocal)
                        return a.IsLocal ? -1 : 1;
                    return b.Score.CompareTo(a.Score);
                });
            }
            else
            {
                rows.Sort((a, b) => b.Score.CompareTo(a.Score));
            }

            var won = forfeitWin;
            if (!won && !isForfeit && !isAbandoned)
            {
                for (var index = 0; index < rows.Count; index++)
                {
                    if (rows[index].IsLocal && (index == 0 || rows[index].Score == rows[0].Score))
                        won = true;
                }
            }

            string headline;
            if (won)
                headline = GameText.Get("ui.gameplay.victory");
            else if (isAbandoned)
                headline = GameText.Get("ui.gameplay.match_abandoned");
            else
                headline = GameText.Get("ui.gameplay.match_over");

            Present(rows, headline, false);
        }

        public static void Clear()
        {
            Rows = Array.Empty<MatchResultRow>();
            RematchAction = null;
            CanRematch = false;
            _rematchLabel = null;
        }
    }
}
