using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Audio;
using Yahtzee.Core;
using Yahtzee.Feedback;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class SettingsScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.Settings;

        private Slider _sfxSlider;
        private Slider _musicSlider;
        private TextMeshProUGUI _sfxPercent;
        private TextMeshProUGUI _musicPercent;
        private Toggle _turnPushToggle;
        private TMP_InputField _nickname;
        private Text _status;
        private LayoutElement _statusLayout;
        private TextMeshProUGUI _versionLabel;
        private TextMeshProUGUI _languageName;
        private Button _languageButton;
        private ScrollRect _scroll;
        private ConfirmModal _deleteConfirm;
        private LanguagePickerModal _languagePicker;
        private bool _busy;

        public override void Show()
        {
            base.Show();
            var rect = (RectTransform)transform;
            UiFactory.EnsureScreenFillsCanvas(rect);
            SettingsChrome.PaintPage(rect);
            UiFactory.FitCanvas(GetComponentInParent<Canvas>());

            Rebuild();
            RefreshFields();
            HideDeleteConfirm();
            HideLanguagePicker();
            UiMotion.PopIn(transform);
        }

        private void LateUpdate()
        {
            SettingsChrome.FitScrollToViewport(_scroll);
            SyncStatusHeight();
        }

        private void OnEnable()
        {
            GameLocale.OnChanged += HandleLocaleChanged;
        }

        private void OnDisable()
        {
            GameLocale.OnChanged -= HandleLocaleChanged;
        }

        private void HandleLocaleChanged()
        {
            if (!isActiveAndEnabled)
                return;

            Rebuild();
            RefreshFields();
        }

        private void Rebuild()
        {
            UiFactory.ClearContent(transform);
            SettingsChrome.PaintPage((RectTransform)transform);
            _deleteConfirm = null;
            _languagePicker = null;
            _languageButton = null;
            _languageName = null;
            _scroll = null;
            Build();
        }

        private void Build()
        {
            var content = SettingsChrome.CreateScrollContent(transform, out _scroll);
            SettingsChrome.AddHeader(content);

            var audio = SettingsChrome.AddSection(content, "ui.settings.section_audio", 24f);
            var audioCard = SettingsChrome.CreateCard(audio, "AudioCard");
            _sfxSlider = SettingsChrome.CreateVolumeRow(
                audioCard.transform,
                "SfxRow",
                SettingsChrome.IconSound,
                25f,
                20f,
                GameText.Get("ui.settings.sfx"),
                GameAudio.SfxVolume,
                out _sfxPercent);
            _sfxSlider.onValueChanged.AddListener(value =>
            {
                GameAudio.SfxVolume = value;
                if (_sfxPercent != null)
                    _sfxPercent.text = SettingsChrome.FormatPercent(value);
            });

            _musicSlider = SettingsChrome.CreateVolumeRow(
                audioCard.transform,
                "MusicRow",
                SettingsChrome.IconMusic,
                20f,
                20f,
                GameText.Get("ui.settings.music"),
                GameAudio.MusicVolume,
                out _musicPercent);
            _musicSlider.onValueChanged.AddListener(value =>
            {
                GameAudio.MusicVolume = value;
                if (_musicPercent != null)
                    _musicPercent.text = SettingsChrome.FormatPercent(value);
            });

            SettingsChrome.AddSeparator(audioCard.transform);
            _turnPushToggle = SettingsChrome.CreateNotifyToggle(
                audioCard.transform,
                PushSettings.TurnNotificationsEnabled);
            _turnPushToggle.onValueChanged.AddListener(value =>
            {
                PushSettings.TurnNotificationsEnabled = value;
                SettingsChrome.ApplyToggleVisual(_turnPushToggle, value);
                GameAudio.PlayUiClick();
            });
            SettingsChrome.LockCardHeight(audioCard);

            var language = SettingsChrome.AddSection(content, "ui.settings.section_language", 24f);
            _languageButton = SettingsChrome.CreateLanguageRow(language, GameLocale.CurrentNativeName);
            _languageName = _languageButton.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
            _languageButton.onClick.AddListener(ShowLanguagePicker);

            var profile = SettingsChrome.AddSection(content, "ui.settings.section_profile", 24f);
            var profileBody = new GameObject("ProfileBody", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            profileBody.layer = gameObject.layer;
            profileBody.transform.SetParent(profile, false);
            var profileLayout = profileBody.GetComponent<VerticalLayoutGroup>();
            profileLayout.spacing = SettingsChrome.Px(16f);
            profileLayout.childControlWidth = true;
            profileLayout.childControlHeight = true;
            profileLayout.childForceExpandWidth = true;
            profileLayout.childForceExpandHeight = false;
            profileBody.GetComponent<LayoutElement>().flexibleWidth = 1f;

            _nickname = SettingsChrome.CreateNicknameCard(profileBody.transform, string.Empty);
            _status = UiFactory.CreateLabel(profileBody.transform, "Status", string.Empty, Mathf.RoundToInt(SettingsChrome.Px(12f)), TextAnchor.MiddleCenter);
            _status.color = SettingsChrome.TextMuted;
            _statusLayout = _status.gameObject.AddComponent<LayoutElement>();
            _statusLayout.preferredHeight = 0f;
            _statusLayout.minHeight = 0f;

            var save = SettingsChrome.CreateSaveButton(profileBody.transform);
            save.onClick.AddListener(() => _ = SaveNickname());

            var data = SettingsChrome.AddSection(content, "ui.settings.section_data", 24f);
            var delete = SettingsChrome.CreateDeleteButton(data);
            delete.onClick.AddListener(ShowDeleteConfirm);

            var about = SettingsChrome.AddSection(content, "ui.settings.section_about", 40f);
            var links = new GameObject("Links", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            links.layer = gameObject.layer;
            links.transform.SetParent(about, false);
            links.GetComponent<LayoutElement>().preferredHeight = SettingsChrome.Px(47f);
            var linksLayout = links.GetComponent<HorizontalLayoutGroup>();
            linksLayout.spacing = SettingsChrome.Px(12f);
            linksLayout.childAlignment = TextAnchor.MiddleCenter;
            linksLayout.childControlWidth = true;
            linksLayout.childControlHeight = true;
            linksLayout.childForceExpandWidth = false;
            linksLayout.childForceExpandHeight = true;

            var privacy = SettingsChrome.CreateAboutChip(links.transform, GameText.Get("ui.settings.privacy"));
            privacy.onClick.AddListener(() => OpenUrl(YahtzeeConfig.Current.PrivacyPolicyUrl));
            var terms = SettingsChrome.CreateAboutChip(links.transform, GameText.Get("ui.settings.terms"));
            terms.onClick.AddListener(() => OpenUrl(YahtzeeConfig.Current.TermsOfServiceUrl));

            var versionWrap = new GameObject("VersionWrap", typeof(RectTransform), typeof(LayoutElement));
            versionWrap.layer = gameObject.layer;
            versionWrap.transform.SetParent(about, false);
            versionWrap.GetComponent<LayoutElement>().preferredHeight = SettingsChrome.Px(23.5f);
            _versionLabel = UiFactory.CreateFigmaLabel(
                versionWrap.transform,
                "AppVersion",
                FormatVersionLine(),
                11f,
                FontWeight.Medium,
                SettingsChrome.TextMuted,
                TextAlignmentOptions.Center,
                0.275f);
            UiFactory.Stretch(_versionLabel.rectTransform);
            var versionRt = _versionLabel.rectTransform;
            versionRt.offsetMin = new Vector2(0f, 0f);
            versionRt.offsetMax = new Vector2(0f, -SettingsChrome.Px(7f));

            SettingsChrome.AddFlexSpacer(content);
            var back = SettingsChrome.CreateBackButton(content);
            back.onClick.AddListener(ReturnToMenu);

            EnsureDeleteConfirm();
            EnsureLanguagePicker();
        }

        private void EnsureDeleteConfirm()
        {
            if (_deleteConfirm != null)
                return;

            var go = ConfirmModalBuilder.BuildRuntime(transform);
            go.transform.SetAsLastSibling();
            _deleteConfirm = go.GetComponent<ConfirmModal>();
            _deleteConfirm.SetContent(
                GameText.Get("ui.settings.delete_confirm_title"),
                GameText.Get("ui.settings.delete_confirm_body"),
                GameText.Get("ui.settings.delete_confirm_action"),
                GameText.Get("ui.common.cancel"),
                destructiveConfirm: true);
            _deleteConfirm.Bind(
                () =>
                {
                    HideDeleteConfirm();
                    _ = DeleteAccount();
                },
                HideDeleteConfirm);
            HideDeleteConfirm();
        }

        private void EnsureLanguagePicker()
        {
            if (_languagePicker != null)
                return;

            var go = LanguagePickerModalBuilder.BuildRuntime(transform);
            go.transform.SetAsLastSibling();
            _languagePicker = go.GetComponent<LanguagePickerModal>();
            _languagePicker.Bind(SelectLanguage, HideLanguagePicker);
            HideLanguagePicker();
        }

        private void ShowLanguagePicker()
        {
            if (_busy)
                return;

            HideDeleteConfirm();
            EnsureLanguagePicker();
            if (_languagePicker == null)
                return;

            _languagePicker.RefreshOptions();
            _languagePicker.gameObject.SetActive(true);
            _languagePicker.transform.SetAsLastSibling();
            _languagePicker.FitNow();
            GameAudio.PlayUiClick();
        }

        private void HideLanguagePicker()
        {
            if (_languagePicker != null)
                _languagePicker.gameObject.SetActive(false);
        }

        private void ShowDeleteConfirm()
        {
            if (_busy)
                return;

            if (NetworkManager.Instance == null || !NetworkManager.Instance.IsAuthenticated)
            {
                ScreenFeedback.SetErrorKey(_status, "ui.settings.need_online");
                return;
            }

            HideLanguagePicker();
            EnsureDeleteConfirm();
            if (_deleteConfirm == null)
                return;

            _deleteConfirm.SetContent(
                GameText.Get("ui.settings.delete_confirm_title"),
                GameText.Get("ui.settings.delete_confirm_body"),
                GameText.Get("ui.settings.delete_confirm_action"),
                GameText.Get("ui.common.cancel"),
                destructiveConfirm: true);
            _deleteConfirm.gameObject.SetActive(true);
            _deleteConfirm.transform.SetAsLastSibling();
            _deleteConfirm.FitNow();
            GameAudio.PlayUiClick();
        }

        private void HideDeleteConfirm()
        {
            if (_deleteConfirm != null)
                _deleteConfirm.gameObject.SetActive(false);
        }

        private void SelectLanguage(string locale)
        {
            HideLanguagePicker();
            GameLocale.Set(locale);
            // HandleLocaleChanged rebuilds the whole screen with the new locale.
        }

        private void PaintLanguage()
        {
            if (_languageName != null)
                _languageName.text = GameLocale.CurrentNativeName;
        }

        private void RefreshFields()
        {
            if (_sfxSlider != null)
                _sfxSlider.SetValueWithoutNotify(GameAudio.SfxVolume);
            if (_sfxPercent != null)
                _sfxPercent.text = SettingsChrome.FormatPercent(GameAudio.SfxVolume);
            if (_musicSlider != null)
                _musicSlider.SetValueWithoutNotify(GameAudio.MusicVolume);
            if (_musicPercent != null)
                _musicPercent.text = SettingsChrome.FormatPercent(GameAudio.MusicVolume);
            if (_turnPushToggle != null)
            {
                _turnPushToggle.SetIsOnWithoutNotify(PushSettings.TurnNotificationsEnabled);
                SettingsChrome.ApplyToggleVisual(_turnPushToggle, PushSettings.TurnNotificationsEnabled);
            }
            PaintLanguage();

            var nickname = GameText.Get("ui.common.guest");
            if (NetworkManager.Instance != null && NetworkManager.Instance.CurrentUser != null
                && !string.IsNullOrWhiteSpace(NetworkManager.Instance.CurrentUser.Nickname))
                nickname = NetworkManager.Instance.CurrentUser.Nickname;
            else
                nickname = PlayerPrefs.GetString("yahtzee.local.nickname", nickname);

            if (_nickname != null)
                _nickname.text = nickname;
            if (_versionLabel != null)
                _versionLabel.text = FormatVersionLine();
            ScreenFeedback.Clear(_status);
            SyncStatusHeight();
        }

        private void SyncStatusHeight()
        {
            if (_statusLayout == null || _status == null)
                return;
            var visible = !string.IsNullOrEmpty(_status.text);
            _statusLayout.preferredHeight = visible ? SettingsChrome.Px(20f) : 0f;
            _statusLayout.minHeight = _statusLayout.preferredHeight;
        }

        private async Task SaveNickname()
        {
            if (_busy || _nickname == null)
                return;

            var value = (_nickname.text ?? string.Empty).Trim();
            if (value.Length < 2)
            {
                ScreenFeedback.SetErrorKey(_status, "ui.settings.nickname_short");
                return;
            }

            _busy = true;
            ScreenFeedback.SetInfo(_status, "ui.settings.saving");
            try
            {
                PlayerPrefs.SetString("yahtzee.local.nickname", value);
                PlayerPrefs.Save();
                if (NetworkManager.Instance != null && NetworkManager.Instance.IsAuthenticated)
                {
                    var profile = await NetworkManager.Instance.UpdateProfileNickname(value);
                    if (profile != null)
                        SkinManager.Remember(profile);
                }

                ScreenFeedback.SetInfo(_status, "ui.settings.saved");
                GameAudio.PlayUiClick();
            }
            catch (Exception exception)
            {
                ScreenFeedback.SetError(_status, exception);
            }
            finally
            {
                _busy = false;
            }
        }

        private async Task DeleteAccount()
        {
            if (_busy || NetworkManager.Instance == null || !NetworkManager.Instance.IsAuthenticated)
            {
                ScreenFeedback.SetErrorKey(_status, "ui.settings.need_online");
                return;
            }

            _busy = true;
            ScreenFeedback.SetInfo(_status, "ui.settings.deleting");
            try
            {
                await NetworkManager.Instance.DeleteAccount();
                PlayerPrefs.DeleteKey(YahtzeeConfig.Current.TokenPrefKey);
                PlayerPrefs.DeleteKey(YahtzeeConfig.Current.ActiveMatchPrefKey);
                PlayerPrefs.Save();
                ScreenFeedback.SetInfo(_status, "ui.settings.delete_ok");
                GameAudio.PlayUiClick();
                if (UIManager.Instance != null)
                    UIManager.Instance.SwitchToScreen(ScreenType.MainMenu);
            }
            catch (Exception exception)
            {
                ScreenFeedback.SetError(_status, exception);
            }
            finally
            {
                _busy = false;
            }
        }

        private static string FormatVersionLine()
        {
            var version = Application.version;
            if (string.IsNullOrWhiteSpace(version))
                version = "0.0.0";

            var build = ResolveBuildNumber();
            if (string.IsNullOrEmpty(build))
                build = "—";
            return GameText.Format("ui.settings.version_line", version, build);
        }

        private static string ResolveBuildNumber()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var pm = activity.Call<AndroidJavaObject>("getPackageManager");
                var packageName = activity.Call<string>("getPackageName");
                using var info = pm.Call<AndroidJavaObject>("getPackageInfo", packageName, 0);
                var code = info.Get<int>("versionCode");
                if (code > 0)
                    return code.ToString();
            }
            catch
            {
                // Fall through to buildGUID.
            }
#endif
            var guid = Application.buildGUID;
            if (string.IsNullOrEmpty(guid) || guid.Length < 8)
                return null;
            return guid.Substring(0, 8);
        }

        private static void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return;
            Application.OpenURL(url);
        }

        private void ReturnToMenu()
        {
            HideDeleteConfirm();
            HideLanguagePicker();
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.MainMenu);
        }
    }
}
