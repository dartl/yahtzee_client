using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    /// <summary>
    /// One lobby list row (name, occupancy, join). Own file so Unity can serialize the script GUID on prefabs.
    /// </summary>
    public sealed class LobbyRoomRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI roomNameLabel;
        [SerializeField] private TextMeshProUGUI occupancyLabel;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject trophyIcon;
        [SerializeField] private Image progressFill;
        [SerializeField] private Button joinButton;
        [SerializeField] private Image rowBackground;

        private Action _join;

        public void Capture(
            TextMeshProUGUI nameLabel,
            TextMeshProUGUI occupancy,
            GameObject lockObject,
            GameObject trophyObject,
            Image fill,
            Button join,
            Image background)
        {
            roomNameLabel = nameLabel;
            occupancyLabel = occupancy;
            lockIcon = lockObject;
            trophyIcon = trophyObject;
            progressFill = fill;
            joinButton = join;
            rowBackground = background;
        }

        public void ResolveBindings()
        {
            if (roomNameLabel == null)
                roomNameLabel = transform.Find("Pad/Copy/TitleRow/RoomName")?.GetComponent<TextMeshProUGUI>();
            if (occupancyLabel == null)
                occupancyLabel = transform.Find("Pad/Copy/Meta/Occupancy")?.GetComponent<TextMeshProUGUI>();
            if (lockIcon == null)
                lockIcon = transform.Find("Pad/Copy/TitleRow/LockIcon")?.gameObject;
            if (trophyIcon == null)
                trophyIcon = transform.Find("Pad/Copy/TitleRow/TrophyIcon")?.gameObject;
            if (progressFill == null)
                progressFill = transform.Find("Pad/Copy/Meta/Progress/Fill")?.GetComponent<Image>();
            if (joinButton == null)
                joinButton = transform.Find("Pad/Join")?.GetComponent<Button>();
            if (rowBackground == null)
                rowBackground = GetComponent<Image>();
        }

        public void Bind(LobbyRoomDto room, Action join)
        {
            _join = join;
            var full = room != null && !room.IsActiveMatch && room.MaxPlayers > 0 && room.CurrentPlayersCount >= room.MaxPlayers;
            var active = room != null && room.IsActiveMatch;
            var asyncRoom = room != null && room.IsAsync && !active;

            if (roomNameLabel != null)
            {
                var title = room != null && !string.IsNullOrWhiteSpace(room.RoomName)
                    ? room.RoomName
                    : GameText.Get("ui.lobby.room_default");
                if (active)
                    title = GameText.Get("ui.lobby.active_badge") + " · " + title;
                roomNameLabel.text = title;
                roomNameLabel.color = full
                    ? LobbyChrome.TextMuted
                    : (active || asyncRoom ? LobbyChrome.AccentAlt : LobbyChrome.TextDark);
            }

            if (occupancyLabel != null)
            {
                if (active)
                {
                    occupancyLabel.text = room.IsMyTurn
                        ? GameText.Get("ui.lobby.my_games_your_turn")
                        : GameText.Get("ui.lobby.my_games_waiting");
                }
                else
                {
                    var current = room != null ? room.CurrentPlayersCount : 0;
                    var max = room != null ? room.MaxPlayers : 0;
                    occupancyLabel.text = GameText.Format("ui.lobby.players_line", current, max);
                }
            }

            if (lockIcon != null)
                lockIcon.SetActive(room != null && room.HasPassword && !active);
            if (trophyIcon != null)
                trophyIcon.SetActive(asyncRoom);

            if (progressFill != null)
            {
                var ratio = 0f;
                if (room != null && room.MaxPlayers > 0)
                    ratio = (float)room.CurrentPlayersCount / room.MaxPlayers;
                LobbyChrome.SetProgress(progressFill, active ? 1f : ratio, full);
                progressFill.transform.parent.gameObject.SetActive(!active);
            }

            if (rowBackground != null)
            {
                rowBackground.color = full ? LobbyChrome.FieldBg : LobbyChrome.PageBg;
                var outline = rowBackground.GetComponent<Outline>();
                if (active || asyncRoom)
                {
                    if (outline == null)
                        outline = rowBackground.gameObject.AddComponent<Outline>();
                    outline.effectColor = LobbyChrome.ActiveBorder;
                    outline.effectDistance = new Vector2(UiFactory.FigmaPx(2f), -UiFactory.FigmaPx(2f));
                    outline.enabled = true;
                }
                else if (outline != null)
                {
                    outline.enabled = false;
                }
            }

            if (joinButton != null)
            {
                var canJoin = !full || active;
                LobbyChrome.SetShadowInteractable(joinButton, canJoin);
                var label = joinButton.transform.Find("Face/Label")?.GetComponent<TextMeshProUGUI>();
                if (label != null)
                {
                    if (!canJoin)
                        label.text = GameText.Get("ui.lobby.no_slots");
                    else if (active)
                        label.text = GameText.Get("ui.lobby.open_match");
                    else
                        label.text = GameText.Get("ui.common.join");
                }

                joinButton.onClick.RemoveListener(ClickJoin);
                joinButton.onClick.AddListener(ClickJoin);
            }

            var canvasGroup = GetComponent<CanvasGroup>();
            if (full && !active)
            {
                if (canvasGroup == null)
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                canvasGroup.alpha = 0.7f;
            }
            else if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
        }

        private void ClickJoin()
        {
            _join?.Invoke();
        }
    }
}
