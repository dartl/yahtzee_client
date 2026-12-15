using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.Localization;

namespace Yahtzee.UI
{

    public static class UiFactory
    {
	private enum ButtonRole
	{
		Primary,
		Secondary,
		Destructive
	}

	public static readonly Color CoinColor = new Color(0.91f, 0.643f, 0.42f, 1f);

	public static readonly Color QuitTextColor = new Color(0.576f, 0.416f, 0.38f, 1f);

	public const float FigmaFrameWidth = 442f;

	public const float FigmaFrameHeight = 889f;

	public const float PilotFrameWidth = 375f;

	public const float PilotFrameHeight = 840f;

	public const float UnityRefWidth = 1080f;

	public const float PageSideNorm = 0.05f;

	public const int PageSidePadPx = 20;

        private static Sprite _roundSprite;

	private static Sprite _menuRoundSprite;

	private static Sprite _softChipSprite;

        private static Sprite _pillSprite;

        private static Sprite _panelSprite;

        private static Sprite _solidSprite;

        private static Sprite _coinSprite;

        private static Sprite _diamondSprite;

        private static Sprite _feltSprite;

        private static Sprite _vignetteSprite;

        private static readonly Dictionary<string, Sprite> IconSprites = new Dictionary<string, Sprite>();

	private static readonly Dictionary<string, Sprite> FigmaIconSprites = new Dictionary<string, Sprite>();

        private static Font _font;

	private static FieldInfo _selectableCountField;

	private static FieldInfo _selectablesArrayField;

	private static FieldInfo _selectableIndexField;

	private static FieldInfo _selectableEnableCalledField;

	private static bool _selectableReflectionResolved;

	private static Sprite _pilotCellSprite;

	private static Sprite _pilotButtonSprite;

	private static Sprite _pilotPanelSprite;

	private static Sprite _circleSprite;

	private static readonly Dictionary<long, Sprite> RoundedSpriteCache = new Dictionary<long, Sprite>();

	public static Color PanelColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.PanelBg;
		}
	}

	public static Color FrameColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.BorderSubtle;
		}
	}

	public static Color MenuBackdropColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.Backdrop;
		}
	}

	public static Color ButtonColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.ButtonAccent;
		}
	}

	public static Color AccentTextColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.TextOnAccent;
		}
	}

	public static Color GlassColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.ButtonSecondaryFace;
		}
	}

	public static Color GlassRimColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.ButtonSecondaryBorder;
		}
	}

	public static Color GlassTextColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.ButtonSecondaryText;
		}
	}

	public static Color ButtonTextColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.ButtonSecondaryText;
		}
	}

	public static Color LabelColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.TextPrimary;
		}
	}

	public static Color TitleGold
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.TextAccent;
		}
	}

	public static Color MutedText
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.TextMuted;
		}
	}

	public static Color RatingColor
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return UIThemeConfig.TextAccent;
		}
	}

        public static Font Font
        {
            get
            {
			if ((UnityEngine.Object)(object)_font != (UnityEngine.Object)null)
			{
                    return _font;
			}
			_font = Resources.Load<Font>("fonts/Nunito/Nunito-Regular");
			if ((UnityEngine.Object)(object)_font == (UnityEngine.Object)null)
			{
				_font = Font.CreateDynamicFontFromOSFont(new string[4] { "Nunito", "Segoe UI", "Arial", "Roboto" }, 32);
			}
			if ((UnityEngine.Object)(object)_font == (UnityEngine.Object)null)
			{
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			}
                return _font;
            }
        }

        public static Sprite CoinSpritePublic => CoinSprite;

	public static float MenuActionHeight
	{
		get
		{
			if (Screen.width <= Screen.height)
			{
				return 140f;
			}
			return 112f;
		}
	}

	public static float MenuActionWidth
	{
		get
		{
			if (Screen.width <= Screen.height)
			{
				return 780f;
			}
			return 920f;
		}
	}

	public static float MenuActionSpacing
	{
		get
		{
			if (Screen.width <= Screen.height)
			{
				return 28f;
			}
			return 22f;
		}
	}

	private static Sprite SoftChipSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_softChipSprite == (UnityEngine.Object)null)
			{
				_softChipSprite = BuildSprite(64, 64, 14);
			}
			return _softChipSprite;
		}
	}

	public static Sprite PilotCellSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_pilotCellSprite == (UnityEngine.Object)null)
			{
				_pilotCellSprite = BuildSprite(64, 64, 16);
			}
			return _pilotCellSprite;
		}
	}

	public static Sprite PilotButtonSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_pilotButtonSprite == (UnityEngine.Object)null)
			{
				_pilotButtonSprite = BuildSprite(120, 60, 20);
			}
			return _pilotButtonSprite;
		}
	}

	public static Sprite PilotPanelSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_pilotPanelSprite == (UnityEngine.Object)null)
			{
				_pilotPanelSprite = BuildSprite(128, 128, 22);
			}
			return _pilotPanelSprite;
		}
	}

	public static Sprite CircleSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_circleSprite == (UnityEngine.Object)null)
			{
				_circleSprite = BuildSprite(32, 32, 16);
			}
			return _circleSprite;
		}
	}

	public static Sprite RoundSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_roundSprite == (UnityEngine.Object)null)
			{
				_roundSprite = BuildSprite(96, 96, 28);
			}
			return _roundSprite;
		}
	}

	public static Sprite MenuRoundSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_menuRoundSprite == (UnityEngine.Object)null)
			{
				_menuRoundSprite = BuildSprite(160, 160, 48);
			}
			return _menuRoundSprite;
		}
	}

	public static Sprite PillSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_pillSprite == (UnityEngine.Object)null)
			{
				_pillSprite = BuildSprite(160, 72, 36);
			}
			return _pillSprite;
		}
	}

	public static Sprite PanelSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_panelSprite == (UnityEngine.Object)null)
			{
				_panelSprite = BuildSprite(128, 128, 24);
			}
			return _panelSprite;
		}
	}

	public static Sprite SolidSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_solidSprite == (UnityEngine.Object)null)
			{
				_solidSprite = BuildSolidSprite(8);
			}
			return _solidSprite;
		}
	}

	private static Sprite FeltBackdropSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_feltSprite == (UnityEngine.Object)null)
			{
				_feltSprite = BuildFeltBackdrop(256, 256);
			}
			return _feltSprite;
		}
	}

	private static Sprite VignetteSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_vignetteSprite == (UnityEngine.Object)null)
			{
				_vignetteSprite = BuildVignette(128);
			}
			return _vignetteSprite;
		}
	}

	private static Sprite CoinSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_coinSprite == (UnityEngine.Object)null)
			{
				_coinSprite = BuildDisc(64);
			}
			return _coinSprite;
		}
	}

	private static Sprite DiamondSprite
	{
		get
		{
			if ((UnityEngine.Object)(object)_diamondSprite == (UnityEngine.Object)null)
			{
				_diamondSprite = BuildDiamond(64);
			}
			return _diamondSprite;
		}
	}

	public static float FigmaPx(float px)
	{
		return px * 2.443439f;
	}

	public static float PilotPx(float px)
	{
		return px;
	}

	public static void ClearMenuIconCache()
	{
		FigmaIconSprites.Clear();
	}

	/// <summary>Warm Main Menu icon Resources so Show does not hitch on LoadAll.</summary>
	public static void PreloadMenuIcons()
	{
		string[] keys = new string[12]
		{
			"wifi",
			"people",
			"settings",
			"shop",
			"custom",
			"quit",
			"arrow_dark",
			"arrow_white",
			"chest",
			"trophy",
			"plus",
			"timer"
		};
		for (int i = 0; i < keys.Length; i++)
		{
			FigmaMenuIcon(keys[i]);
		}
	}

	public static float FigmaTracking(float trackingPx, float fontSizePx)
	{
		if (fontSizePx <= 0.01f)
		{
			return 0f;
		}
		return trackingPx / fontSizePx * 100f;
	}

	public static TextMeshProUGUI StyleFigmaTmp(TextMeshProUGUI label, string text, float figmaSizePx, FontWeight weight, Color color, TextAlignmentOptions alignment, float trackingPx = 0f)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)label == (UnityEngine.Object)null)
		{
			return null;
		}
		TMP_FontAsset tMP_FontAsset = ResolveTmpFont();
		if ((UnityEngine.Object)(object)tMP_FontAsset != (UnityEngine.Object)null)
		{
			label.font = tMP_FontAsset;
		}
		label.text = text ?? string.Empty;
		label.color = color;
		label.alignment = alignment;
		label.enableAutoSizing = false;
		label.fontSize = FigmaPx(figmaSizePx);
		label.fontWeight = weight;
		// Nunito Regular SDF has a real Font Weights table (Light…ExtraBold).
		// Keep style Normal so TMP swaps typefaces via fontWeight instead of fake bold.
		label.fontStyle = FontStyles.Normal;
		label.isRightToLeftText = Yahtzee.Localization.GameLocale.IsRightToLeft;
		label.characterSpacing = FigmaTracking(trackingPx, figmaSizePx);
		label.lineSpacing = 0f;
		label.paragraphSpacing = 0f;
		label.enableWordWrapping = false;
		label.overflowMode = TextOverflowModes.Overflow;
		label.raycastTarget = false;
		label.richText = false;
		return label;
	}

	public static TextMeshProUGUI CreateFigmaLabel(Transform parent, string name, string text, float figmaSizePx, FontWeight weight, Color color, TextAlignmentOptions alignment, float trackingPx = 0f)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		Transform val = (((UnityEngine.Object)(object)parent != (UnityEngine.Object)null) ? parent.Find(name) : null);
		TextMeshProUGUI textMeshProUGUI;
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			textMeshProUGUI = ((Component)val).GetComponent<TextMeshProUGUI>();
			if ((UnityEngine.Object)(object)textMeshProUGUI == (UnityEngine.Object)null)
			{
				textMeshProUGUI = ((Component)val).gameObject.AddComponent<TextMeshProUGUI>();
			}
		}
		else
		{
			GameObject val2 = new GameObject(name, new System.Type[1] { typeof(RectTransform) })
			{
				layer = ((Component)parent).gameObject.layer
			};
			val2.transform.SetParent(parent, false);
			textMeshProUGUI = val2.AddComponent<TextMeshProUGUI>();
		}
		return StyleFigmaTmp(textMeshProUGUI, text, figmaSizePx, weight, color, alignment, trackingPx);
	}

	public static TextMeshProUGUI EnsureFigmaButtonCaption(Button button, string text, float figmaSizePx, FontWeight weight, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
	{
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return null;
		}
		DestroyChild(((Component)button).transform, "FigmaLabel");
		Transform val = ((Component)button).transform.Find("Content");
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			DestroyChild(val, "FigmaLabel");
		}
		Transform val2 = FindButtonCaptionTransform(button);
		if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null && (UnityEngine.Object)(object)((Component)val2).GetComponent<Text>() != (UnityEngine.Object)null)
		{
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)((Component)val2).gameObject);
			val2 = null;
		}
		TextMeshProUGUI textMeshProUGUI;
		if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
		{
			Transform val3 = (((UnityEngine.Object)(object)val != (UnityEngine.Object)null) ? val : ((Component)button).transform);
			GameObject val4 = new GameObject("Label", new System.Type[1] { typeof(RectTransform) })
			{
				layer = ((Component)button).gameObject.layer
			};
			val4.transform.SetParent(val3, false);
			textMeshProUGUI = val4.AddComponent<TextMeshProUGUI>();
			Stretch(val4.GetComponent<RectTransform>());
		}
		else
		{
			textMeshProUGUI = ((Component)val2).GetComponent<TextMeshProUGUI>();
			if ((UnityEngine.Object)(object)textMeshProUGUI == (UnityEngine.Object)null)
			{
				textMeshProUGUI = ((Component)val2).gameObject.AddComponent<TextMeshProUGUI>();
			}
			((Component)val2).gameObject.SetActive(true);
		}
		StripExtraButtonTmpCaptions(button, textMeshProUGUI);
		StyleFigmaTmp(textMeshProUGUI, text, figmaSizePx, weight, color, alignment);
		textMeshProUGUI.fontSize = CaptionSizeForCanvas(((Component)button).GetComponentInParent<Canvas>(), figmaSizePx);
		textMeshProUGUI.raycastTarget = false;
		((Component)textMeshProUGUI).gameObject.SetActive(true);
		return textMeshProUGUI;
	}

	private static Transform FindButtonCaptionTransform(Button button)
	{
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return null;
		}
		Transform val = ((Component)button).transform.Find("Content");
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			Transform val2 = val.Find("Label");
			if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
			{
				return val2;
			}
		}
		return ((Component)button).transform.Find("Label");
	}

	public static float CaptionSizeForCanvas(Canvas canvas, float designPx)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		CanvasScaler canvasScaler = (((UnityEngine.Object)(object)canvas != (UnityEngine.Object)null) ? ((Component)canvas).GetComponent<CanvasScaler>() : null);
		if ((UnityEngine.Object)(object)canvasScaler == (UnityEngine.Object)null)
		{
			return FigmaPx(designPx);
		}
		float x = canvasScaler.referenceResolution.x;
		if (Mathf.Abs(x - 375f) < 1f || Mathf.Abs(x - 840f) < 1f)
		{
			return designPx;
		}
		return FigmaPx(designPx);
	}

	public static TextMeshProUGUI GetButtonCaptionTmp(Button button)
	{
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return null;
		}
		Transform val = FindButtonCaptionTransform(button);
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			TextMeshProUGUI component = ((Component)val).GetComponent<TextMeshProUGUI>();
			if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
			{
				return component;
			}
		}
		Transform val2 = ((Component)button).transform.Find("FigmaLabel");
		if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
		{
			TextMeshProUGUI component2 = ((Component)val2).GetComponent<TextMeshProUGUI>();
			if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
			{
				return component2;
			}
		}
		return null;
	}

	private static void DestroyChild(Transform parent, string childName)
	{
		if ((UnityEngine.Object)(object)parent == (UnityEngine.Object)null)
		{
                return;
		}
		Transform val = parent.Find(childName);
		if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null))
		{
			((Component)val).gameObject.SetActive(false);
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy((UnityEngine.Object)(object)((Component)val).gameObject);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)((Component)val).gameObject);
			}
		}
	}

	private static void StripExtraButtonTmpCaptions(Button button, TextMeshProUGUI keep)
	{
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null || (UnityEngine.Object)(object)keep == (UnityEngine.Object)null)
		{
			return;
		}
		Transform val = ((Component)button).transform.Find("RollsBadge");
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			Transform val2 = ((Component)button).transform.Find("Content");
			if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
			{
				val = val2.Find("RollsBadge");
			}
		}
		TextMeshProUGUI[] componentsInChildren = ((Component)button).GetComponentsInChildren<TextMeshProUGUI>(true);
		foreach (TextMeshProUGUI textMeshProUGUI in componentsInChildren)
		{
			if ((UnityEngine.Object)(object)textMeshProUGUI == (UnityEngine.Object)null || (UnityEngine.Object)(object)textMeshProUGUI == (UnityEngine.Object)(object)keep || ((UnityEngine.Object)(object)val != (UnityEngine.Object)null && textMeshProUGUI.transform.IsChildOf(val)))
			{
				continue;
			}
			string name = ((UnityEngine.Object)((Component)textMeshProUGUI).gameObject).name;
			if (name == "Label" || name == "FigmaLabel")
			{
				((Component)textMeshProUGUI).gameObject.SetActive(false);
				if (Application.isPlaying)
				{
					UnityEngine.Object.Destroy((UnityEngine.Object)(object)((Component)textMeshProUGUI).gameObject);
				}
				else
				{
					UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)((Component)textMeshProUGUI).gameObject);
				}
			}
			else if ((UnityEngine.Object)(object)textMeshProUGUI.transform.parent == (UnityEngine.Object)(object)((Component)button).transform)
			{
				((Component)textMeshProUGUI).gameObject.SetActive(false);
			}
		}
	}

        public static void EnsureScreenFillsCanvas(RectTransform screen)
        {
		if ((UnityEngine.Object)(object)screen == (UnityEngine.Object)null)
		{
                return;
		}
		Canvas componentInParent = ((Component)screen).GetComponentInParent<Canvas>();
		if ((UnityEngine.Object)(object)componentInParent != (UnityEngine.Object)null && (UnityEngine.Object)(object)((Transform)screen).parent != (UnityEngine.Object)(object)((Component)componentInParent).transform)
		{
			((Transform)screen).SetParent(((Component)componentInParent).transform, false);
		}

		// Repair Overlay root before measuring the screen — Editor resize can leave the
		// canvas taller than the Game view (Screen/safeArea 2280 vs pixelRect 1920).
		RepairOverlayCanvas(componentInParent);

		((Transform)screen).SetAsLastSibling();
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.pivot = new Vector2(0.5f, 0.5f);
            screen.offsetMin = Vector2.zero;
            screen.offsetMax = Vector2.zero;
            screen.sizeDelta = Vector2.zero;
            screen.anchoredPosition = Vector2.zero;
		((Transform)screen).localScale = Vector3.one;
		((Transform)screen).localRotation = Quaternion.identity;
            Canvas.ForceUpdateCanvases();
		Rect rect = screen.rect;
		// During editor Game-view / window drag, rect can briefly report tiny sizes.
		// Never switch to a centered 1600×900 fallback while already stretch-filling —
		// that left letterbox gutters that looked like a thick gray bar.
		if (rect.width >= 8f && rect.height >= 8f)
                return;
        }

	/// <summary>
	/// Syncs Screen Space Overlay canvas root to the active display / Screen size.
	/// </summary>
	public static void RepairOverlayCanvas(Canvas canvas)
	{
		if (canvas == null)
			return;

		var fit = canvas.GetComponent<SafeAreaFit>();
		if (fit != null)
		{
			if (!fit.enabled)
				fit.enabled = true;
			fit.ForceApply();
			return;
		}

		if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
			return;

		var root = canvas.transform as RectTransform;
		if (root == null || canvas.scaleFactor < 0.01f)
			return;

		var w = Mathf.Max(Screen.width, Display.main.renderingWidth);
		var h = Mathf.Max(Screen.height, Display.main.renderingHeight);
		var pixel = canvas.pixelRect;
		if (pixel.width > w)
			w = Mathf.RoundToInt(pixel.width);
		if (pixel.height > h)
			h = Mathf.RoundToInt(pixel.height);
		if (w < 1 || h < 1)
			return;

		var size = new Vector2(w / canvas.scaleFactor, h / canvas.scaleFactor);
		root.anchorMin = Vector2.zero;
		root.anchorMax = Vector2.zero;
		root.pivot = new Vector2(0.5f, 0.5f);
		root.sizeDelta = size;
		root.anchoredPosition = size * 0.5f;
        }

        public static void PrepareScreen(RectTransform screen, bool dimBackground)
        {
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.pivot = new Vector2(0.5f, 0.5f);
            screen.offsetMin = Vector2.zero;
            screen.offsetMax = Vector2.zero;
		((Transform)screen).localScale = Vector3.one;
		((Transform)screen).localPosition = Vector3.zero;
		if (dimBackground)
		{
			ApplyMenuBackdrop(screen, MenuBackdropSprite());
		}
	}

	public static void ClearContent(Transform screen)
	{
		if ((UnityEngine.Object)(object)screen == (UnityEngine.Object)null)
		{
                return;
		}
		for (int num = screen.childCount - 1; num >= 0; num--)
		{
			Transform child = screen.GetChild(num);
			if (!((UnityEngine.Object)(object)child == (UnityEngine.Object)null))
			{
				string name = ((UnityEngine.Object)child).name;
				if (!(name == "MenuBackdrop") && !(name == "MenuVignette"))
				{
					DestroyUiObject(((Component)child).gameObject);
				}
			}
		}
	}

	public static void DestroyUiObject(GameObject go)
	{
		if (!((UnityEngine.Object)(object)go == (UnityEngine.Object)null))
		{
			PrepareSelectablesForTeardown(go.transform);
			if (go.activeSelf)
			{
				go.SetActive(false);
			}
			if (Application.isPlaying)
			{
				UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)go);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)go, true);
			}
		}
	}

	public static void PrepareSelectablesForTeardown(Transform root)
	{
		if ((UnityEngine.Object)(object)root == (UnityEngine.Object)null)
		{
                return;
		}
		if ((UnityEngine.Object)(object)EventSystem.current != (UnityEngine.Object)null)
		{
			EventSystem.current.SetSelectedGameObject(null);
		}
		EnsureSelectableReflection();
		if (!(_selectableCountField == null) && !(_selectablesArrayField == null) && !(_selectableIndexField == null) && !(_selectableEnableCalledField == null))
		{
			SanitizeSelectableRegistry();
			Selectable[] componentsInChildren = ((Component)root).GetComponentsInChildren<Selectable>(true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				UnregisterSelectableSafe(componentsInChildren[i]);
			}
		}
	}

	public static void SanitizeSelectableRegistry()
	{
		EnsureSelectableReflection();
		if (_selectableCountField == null || _selectablesArrayField == null || _selectableIndexField == null || _selectableEnableCalledField == null)
		{
			return;
		}
		Selectable[] array = (Selectable[])_selectablesArrayField.GetValue(null);
		if (array == null)
		{
			_selectableCountField.SetValue(null, 0);
			RepairOrphanSelectables(null, 0);
			return;
		}
		int num = (int)_selectableCountField.GetValue(null);
		if (num < 0)
		{
			num = 0;
		}
		if (num > array.Length)
		{
			num = array.Length;
		}
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			Selectable selectable = array[i];
			array[i] = null;
			if ((UnityEngine.Object)(object)selectable == (UnityEngine.Object)null)
			{
                    continue;
			}
			bool flag = false;
			try
			{
				flag = (bool)_selectableEnableCalledField.GetValue(selectable);
			}
			catch
			{
                    continue;
			}
			if (flag)
			{
				if (!((Behaviour)selectable).isActiveAndEnabled)
				{
					_selectableEnableCalledField.SetValue(selectable, false);
					continue;
				}
				array[num2] = selectable;
				_selectableIndexField.SetValue(selectable, num2);
				num2++;
			}
		}
		for (int j = num2; j < array.Length; j++)
		{
			array[j] = null;
		}
		_selectableCountField.SetValue(null, num2);
		RepairOrphanSelectables(array, num2);
	}

	private static void RepairOrphanSelectables(Selectable[] array, int count)
	{
		Selectable[] all = UnityEngine.Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		for (int i = 0; i < all.Length; i++)
		{
			Selectable selectable = all[i];
			if ((UnityEngine.Object)(object)selectable == (UnityEngine.Object)null)
				continue;
			bool enableCalled;
			try { enableCalled = (bool)_selectableEnableCalledField.GetValue(selectable); }
			catch { continue; }
			if (!enableCalled)
				continue;
			bool listed = false;
			if (array != null)
			{
				for (int k = 0; k < count; k++)
				{
					if (!object.ReferenceEquals(array[k], selectable))
						continue;
					listed = true;
					break;
				}
			}
			if (listed)
				continue;
			if (!selectable.isActiveAndEnabled || array == null)
			{
				_selectableEnableCalledField.SetValue(selectable, false);
				continue;
			}
			if (count == array.Length)
			{
				Selectable[] grown = new Selectable[array.Length * 2];
				System.Array.Copy(array, grown, array.Length);
				array = grown;
				_selectablesArrayField.SetValue(null, array);
			}
			array[count] = selectable;
			_selectableIndexField.SetValue(selectable, count);
			count++;
		}
		_selectableCountField.SetValue(null, count);
	}

	/// <summary>
	/// Forces every Selectable's m_EnableCalled=false and zeroes s_SelectableCount so a mass
	/// teardown (Play Mode exit / domain reload) cannot IndexOutOfRange inside OnDisable.
	/// </summary>
	public static void NeutralizeSelectableRegistry()
	{
		EnsureSelectableReflection();
		if (_selectableEnableCalledField == null || _selectableCountField == null || _selectablesArrayField == null)
                return;

		// 1) Clear flags on everything currently in the static array (most reliable).
		var array = (Selectable[])_selectablesArrayField.GetValue(null);
		var count = 0;
		try
		{
			count = (int)_selectableCountField.GetValue(null);
		}
		catch
		{
			count = 0;
		}

		if (array != null)
		{
			if (count < 0)
				count = 0;
			if (count > array.Length)
				count = array.Length;

			for (var i = 0; i < array.Length; i++)
			{
				var selectable = array[i];
				array[i] = null;
				if (selectable == null)
					continue;
				try
				{
					_selectableEnableCalledField.SetValue(selectable, false);
				}
				catch
				{
					// ignored — object may already be torn down
				}
			}
		}

		_selectableCountField.SetValue(null, 0);

		// 2) Sweep scene/prefab instances FindObjects may still see with a stale flag.
		var all = UnityEngine.Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		for (var i = 0; i < all.Length; i++)
		{
			var selectable = all[i];
			if (selectable == null)
				continue;
			try
			{
				_selectableEnableCalledField.SetValue(selectable, false);
			}
			catch
			{
				// ignored
			}
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetSelectableReflectionOnSubsystemRegistration()
	{
		_selectableReflectionResolved = false;
		_selectableCountField = null;
		_selectablesArrayField = null;
		_selectableIndexField = null;
		_selectableEnableCalledField = null;
	}

	private static void EnsureSelectableReflection()
	{
		if (!_selectableReflectionResolved)
		{
			_selectableReflectionResolved = true;
			System.Type typeFromHandle = typeof(Selectable);
			_selectableCountField = typeFromHandle.GetField("s_SelectableCount", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
			_selectablesArrayField = typeFromHandle.GetField("s_Selectables", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
			_selectableIndexField = typeFromHandle.GetField("m_CurrentIndex", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
			_selectableEnableCalledField = typeFromHandle.GetField("m_EnableCalled", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
		}
	}

	private static void UnregisterSelectableSafe(Selectable selectable)
	{
		if ((UnityEngine.Object)(object)selectable == (UnityEngine.Object)null)
		{
			return;
		}
		bool flag;
		try
		{
			flag = (bool)_selectableEnableCalledField.GetValue(selectable);
		}
		catch
		{
			return;
		}
		if (!flag)
		{
			return;
		}
		Selectable[] array = (Selectable[])_selectablesArrayField.GetValue(null);
		int num = (int)_selectableCountField.GetValue(null);
		if (array == null)
		{
			_selectableEnableCalledField.SetValue(selectable, false);
			_selectableCountField.SetValue(null, 0);
			return;
		}
		if (num < 0)
		{
			num = 0;
		}
		if (num > array.Length)
		{
			num = array.Length;
		}
		int num2 = -1;
		int num3 = (int)_selectableIndexField.GetValue(selectable);
		if (num3 >= 0 && num3 < num && array[num3] == selectable)
		{
			num2 = num3;
            }
            else
            {
			for (int i = 0; i < num; i++)
			{
				if (array[i] == selectable)
				{
					num2 = i;
					break;
				}
			}
		}
		if (num2 < 0)
		{
			_selectableEnableCalledField.SetValue(selectable, false);
			_selectableCountField.SetValue(null, num);
			return;
		}
		num--;
		Selectable selectable2 = (array[num2] = array[num]);
		array[num] = null;
		if ((UnityEngine.Object)(object)selectable2 != (UnityEngine.Object)null)
		{
			_selectableIndexField.SetValue(selectable2, num2);
		}
		_selectableCountField.SetValue(null, num);
		_selectableEnableCalledField.SetValue(selectable, false);
	}

	public static void ApplyMenuBackdrop(RectTransform screen, Sprite sprite)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)screen == (UnityEngine.Object)null)
		{
                return;
		}
		Image component = ((Component)screen).GetComponent<Image>();
		if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
		{
			component.color = Color.clear;
			component.raycastTarget = false;
		}
		Transform val = ((Transform)screen).Find("MenuBackdrop");
		Image component2;
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			GameObject val2 = new GameObject("MenuBackdrop", new System.Type[2]
			{
				typeof(RectTransform),
				typeof(Image)
			})
			{
				layer = ((Component)screen).gameObject.layer
			};
			val2.transform.SetParent((Transform)(object)screen, false);
			val2.transform.SetAsFirstSibling();
			Stretch(val2.GetComponent<RectTransform>());
			component2 = val2.GetComponent<Image>();
		}
		else
		{
			val.SetAsFirstSibling();
			component2 = ((Component)val).GetComponent<Image>();
		}
		if (!((UnityEngine.Object)(object)component2 == (UnityEngine.Object)null))
		{
			if ((UnityEngine.Object)(object)sprite != (UnityEngine.Object)null)
			{
				component2.sprite = sprite;
				component2.color = Color.white;
			}
			else
			{
				component2.sprite = SolidSprite;
				component2.color = MenuBackdropColor;
			}
			component2.type = Image.Type.Simple;
			component2.preserveAspect = false;
			component2.raycastTarget = true;
			Transform val3 = ((Transform)screen).Find("MenuVignette");
			if ((UnityEngine.Object)(object)val3 != (UnityEngine.Object)null)
			{
				((Component)val3).gameObject.SetActive(false);
			}
			Transform val4 = ((Transform)screen).Find("GlassScrim");
			if ((UnityEngine.Object)(object)val4 != (UnityEngine.Object)null)
			{
				UnityEngine.Object.Destroy((UnityEngine.Object)(object)((Component)val4).gameObject);
			}
		}
	}

	private static void EnsureVignette(RectTransform screen)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		Transform val = ((Transform)screen).Find("MenuVignette");
		Image component;
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			GameObject val2 = new GameObject("MenuVignette", new System.Type[2]
			{
				typeof(RectTransform),
				typeof(Image)
			})
			{
				layer = ((Component)screen).gameObject.layer
			};
			val2.transform.SetParent((Transform)(object)screen, false);
			val2.transform.SetSiblingIndex(1);
			Stretch(val2.GetComponent<RectTransform>());
			component = val2.GetComponent<Image>();
		}
		else
		{
			val.SetSiblingIndex(1);
			component = ((Component)val).GetComponent<Image>();
		}
		if (!((UnityEngine.Object)(object)component == (UnityEngine.Object)null))
		{
			component.sprite = VignetteSprite;
			component.type = Image.Type.Simple;
			component.color = Color.white;
			component.raycastTarget = false;
			component.preserveAspect = false;
		}
        }

        public static Image CreatePanel(Transform parent, string name)
        {
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected Obj, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name, new System.Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		});
		val.layer = ((Component)parent).gameObject.layer;
		val.transform.SetParent(parent, false);
		Image component = val.GetComponent<Image>();
		component.sprite = PanelSprite;
		component.type = Image.Type.Sliced;
		component.color = PanelColor;
		component.raycastTarget = true;
		EnsureNeonOutline(val, GlassRimColor);
		return component;
	}

        public static RectTransform CreateContentRoot(Transform parent, string name)
        {
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name, new System.Type[1] { typeof(RectTransform) })
		{
			layer = ((Component)parent).gameObject.layer
		};
		val.transform.SetParent(parent, false);
		return val.GetComponent<RectTransform>();
	}

        public static void ApplyOpaqueMenuBackground(RectTransform screen)
        {
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)screen == (UnityEngine.Object)null)
		{
                return;
		}
		PrepareScreen(screen, dimBackground: true);
		Transform val = ((Transform)screen).Find("MenuBackdrop");
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
                return;
		}
		Image component = ((Component)val).GetComponent<Image>();
		if (!((UnityEngine.Object)(object)component == (UnityEngine.Object)null))
		{
			component.sprite = SolidSprite;
			component.type = Image.Type.Simple;
			component.color = UIThemeConfig.Backdrop;
			component.raycastTarget = true;
			val.SetAsFirstSibling();
			Transform val2 = ((Transform)screen).Find("MenuVignette");
			if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
			{
				((Component)val2).gameObject.SetActive(false);
			}
		}
	}

        /// <summary>
        /// Opaque menu backdrop in the screen page color. ApplyOpaqueMenuBackground
        /// resets the backdrop to the menu cream, which leaves outline Back fills lighter.
        /// </summary>
        public static void PaintMenuBackdrop(RectTransform screen, Color color)
        {
            ApplyOpaqueMenuBackground(screen);
            if (screen == null)
                return;

            var backdrop = screen.Find("MenuBackdrop");
            var image = backdrop != null ? backdrop.GetComponent<Image>() : null;
            if (image != null)
                image.color = color;
        }

        public static RectTransform BeginScrollForm(Transform parent, out ScrollRect scroll)
        {
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Expected Obj, but got Unknown
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Expected Obj, but got Unknown
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Expected Obj, but got Unknown
		bool flag = Screen.width > Screen.height;
		GameObject val = new GameObject("MenuScroll", new System.Type[3]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(ScrollRect)
		});
		val.layer = ((Component)parent).gameObject.layer;
		val.transform.SetParent(parent, false);
		Image component = val.GetComponent<Image>();
		component.color = Color.clear;
		component.raycastTarget = true;
		RectTransform component2 = val.GetComponent<RectTransform>();
		Place(component2, 0.05f, 0.03f, 0.95f, 0.97f);
		component2.offsetMin = Vector2.zero;
		component2.offsetMax = Vector2.zero;
		GameObject val2 = new GameObject("Viewport", new System.Type[3]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(RectMask2D)
		});
		val2.layer = ((Component)parent).gameObject.layer;
		val2.transform.SetParent(val.transform, false);
		Image component3 = val2.GetComponent<Image>();
		component3.color = Color.clear;
		component3.raycastTarget = true;
		Stretch(val2.GetComponent<RectTransform>());
		GameObject val3 = new GameObject("Content", new System.Type[3]
		{
			typeof(RectTransform),
			typeof(VerticalLayoutGroup),
			typeof(ContentSizeFitter)
		})
		{
			layer = ((Component)parent).gameObject.layer
		};
		val3.transform.SetParent(val2.transform, false);
		RectTransform component4 = val3.GetComponent<RectTransform>();
		component4.anchorMin = Vector2.zero;
		component4.anchorMax = Vector2.one;
		component4.pivot = new Vector2(0.5f, 0.5f);
		component4.offsetMin = Vector2.zero;
		component4.offsetMax = Vector2.zero;
		component4.anchoredPosition = Vector2.zero;
		component4.sizeDelta = Vector2.zero;
		VerticalLayoutGroup component5 = val3.GetComponent<VerticalLayoutGroup>();
		component5.padding = new RectOffset(20, 20, flag ? 24 : 40, flag ? 24 : 40);
		component5.spacing = MenuActionSpacing;
		component5.childAlignment = (TextAnchor)4;
		component5.childControlWidth = true;
		component5.childControlHeight = true;
		component5.childForceExpandWidth = false;
		component5.childForceExpandHeight = false;
		ContentSizeFitter component6 = val3.GetComponent<ContentSizeFitter>();
		component6.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
		component6.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
		((Behaviour)component6).enabled = false;
		scroll = val.GetComponent<ScrollRect>();
		scroll.viewport = val2.GetComponent<RectTransform>();
		scroll.content = component4;
            scroll.horizontal = false;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 48f;
            MenuFormFitter.Bind(scroll);
		return component4;
        }

        public static void FinalizeMenuForm(ScrollRect scroll)
        {
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)scroll == (UnityEngine.Object)null || (UnityEngine.Object)(object)scroll.content == (UnityEngine.Object)null || (UnityEngine.Object)(object)scroll.viewport == (UnityEngine.Object)null)
		{
                return;
		}
            Canvas.ForceUpdateCanvases();
		Transform transform = ((Component)scroll).transform;
		RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(val);
		}
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.viewport);
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
		VerticalLayoutGroup component = ((Component)scroll.content).GetComponent<VerticalLayoutGroup>();
		if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
		{
			component.spacing = MenuActionSpacing;
		}
		ContentSizeFitter component2 = ((Component)scroll.content).GetComponent<ContentSizeFitter>();
		if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
		{
			((Behaviour)component2).enabled = false;
		}
		float num = MeasureMenuContentHeight(scroll.content);
		Rect rect = scroll.viewport.rect;
		float height = rect.height;
		if (height < 8f && (UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			rect = val.rect;
			height = rect.height;
		}
		if (height < 8f)
		{
                MenuFormFitter.Bind(scroll);
                return;
            }
		RectTransform content = scroll.content;
		if (num <= height - 4f)
		{
                content.anchorMin = Vector2.zero;
                content.anchorMax = Vector2.one;
                content.pivot = new Vector2(0.5f, 0.5f);
                content.offsetMin = Vector2.zero;
                content.offsetMax = Vector2.zero;
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;
			if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
			{
				component.childAlignment = (TextAnchor)4;
			}
			if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
			{
				((Behaviour)component2).enabled = false;
			}
                scroll.vertical = false;
                scroll.normalizedPosition = new Vector2(0f, 0.5f);
            }
            else
            {
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
			content.sizeDelta = new Vector2(0f, num);
			if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
			{
				component.childAlignment = (TextAnchor)1;
			}
			if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
			{
				component2.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
				((Behaviour)component2).enabled = true;
			}
                scroll.vertical = true;
                scroll.normalizedPosition = new Vector2(0f, 1f);
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            }
        }

        private static float MeasureMenuContentHeight(RectTransform content)
        {
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)content == (UnityEngine.Object)null)
		{
                return 1f;
		}
		VerticalLayoutGroup component = ((Component)content).GetComponent<VerticalLayoutGroup>();
		float num = (((UnityEngine.Object)(object)component != (UnityEngine.Object)null) ? ((float)(component.padding.top + component.padding.bottom)) : 0f);
		float num2 = (((UnityEngine.Object)(object)component != (UnityEngine.Object)null) ? component.spacing : 0f);
		float num3 = num;
		int num4 = 0;
		for (int i = 0; i < ((Transform)content).childCount; i++)
		{
			Transform child = ((Transform)content).GetChild(i);
			RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
			if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null) && ((Component)val).gameObject.activeInHierarchy)
			{
				LayoutElement component2 = ((Component)val).GetComponent<LayoutElement>();
				float num5 = 0f;
				if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null && component2.preferredHeight > 0f)
				{
					num5 = component2.preferredHeight;
				}
				else if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null && component2.minHeight > 0f)
				{
					num5 = component2.minHeight;
				}
				else
				{
					Rect rect = val.rect;
					num5 = Mathf.Max(rect.height, LayoutUtility.GetPreferredHeight(val));
				}
				if (num5 < 1f)
				{
					num5 = MenuActionHeight;
				}
				if (num4 > 0)
				{
					num3 += num2;
				}
				num3 += num5;
				num4++;
			}
		}
		return Mathf.Max(1f, num3);
        }

        public static void SizeMenuRow(Component target, float height)
        {
		if ((UnityEngine.Object)(object)target == (UnityEngine.Object)null)
		{
                return;
		}
		Transform transform = target.transform;
		RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null))
		{
			LayoutElement layoutElement = ((Component)val).GetComponent<LayoutElement>();
			if ((UnityEngine.Object)(object)layoutElement == (UnityEngine.Object)null)
			{
				layoutElement = ((Component)val).gameObject.AddComponent<LayoutElement>();
			}
			layoutElement.minHeight = height;
			layoutElement.preferredHeight = height;
			layoutElement.flexibleHeight = 0f;
			layoutElement.flexibleWidth = 0f;
			layoutElement.minWidth = MenuActionWidth * 0.92f;
			layoutElement.preferredWidth = MenuActionWidth;
		}
        }

        public static void SizeMenuAction(Component target, float height = -1f)
        {
		float height2 = ((height > 0f) ? Mathf.Max(height, MenuActionHeight) : MenuActionHeight);
		SizeMenuRow(target, height2);
        }

        public static Text AddMenuTitle(Transform parent, string title, string subtitle = null)
        {
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		Text text = CreateLabel(parent, "Title", title, 42, (TextAnchor)4);
		text.fontStyle = (FontStyle)1;
		text.color = TitleGold;
		text.resizeTextForBestFit = true;
		text.resizeTextMinSize = 28;
		text.resizeTextMaxSize = 48;
		SizeMenuRow((Component)(object)text, 52f);
            if (!string.IsNullOrEmpty(subtitle))
            {
			Text text2 = CreateLabel(parent, "Subtitle", subtitle, 22, (TextAnchor)4);
			text2.color = MutedText;
			text2.resizeTextForBestFit = true;
			text2.resizeTextMinSize = 16;
			text2.resizeTextMaxSize = 24;
			SizeMenuRow((Component)(object)text2, 34f);
		}
		return text;
        }

        public static Text AddMenuCaption(Transform parent, string text)
        {
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		Text text2 = CreateLabel(parent, "Caption", text, 22, (TextAnchor)4);
		text2.color = LabelColor;
		SizeMenuRow((Component)(object)text2, 32f);
		return text2;
        }

        public static Button AddMenuAction(Transform parent, string label, bool accent, float height = -1f)
        {
		Button button = (accent ? CreatePrimaryButton(parent, label) : CreateMenuRow(parent, label));
		SizeMenuAction((Component)(object)button, height);
		Text componentInChildren = ((Component)button).GetComponentInChildren<Text>();
		if ((UnityEngine.Object)(object)componentInChildren != (UnityEngine.Object)null)
		{
			componentInChildren.fontSize = 32;
			componentInChildren.resizeTextForBestFit = true;
			componentInChildren.resizeTextMinSize = 20;
			componentInChildren.resizeTextMaxSize = 36;
		}
            return button;
        }

        public static RectTransform CreateFramedCard(Transform parent, string name)
        {
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected Obj, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name, new System.Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		});
		val.layer = ((Component)parent).gameObject.layer;
		val.transform.SetParent(parent, false);
		Image component = val.GetComponent<Image>();
		component.sprite = PanelSprite;
		component.type = Image.Type.Sliced;
		component.color = UIThemeConfig.CardBg;
		component.raycastTarget = false;
		EnsureSoftShadow(val);
		Shadow component2 = val.GetComponent<Shadow>();
		if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
		{
			component2.effectColor = new Color(0.133f, 0.153f, 0.125f, 0.04f);
			component2.effectDistance = new Vector2(0f, 0f - FigmaPx(3f));
		}
		GameObject val2 = new GameObject("Inner", new System.Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		})
		{
			layer = ((Component)parent).gameObject.layer
		};
		val2.transform.SetParent(val.transform, false);
		Image component3 = val2.GetComponent<Image>();
		component3.sprite = PanelSprite;
		component3.type = Image.Type.Sliced;
		component3.color = UIThemeConfig.CardBg;
		component3.raycastTarget = true;
		RectTransform component4 = val2.GetComponent<RectTransform>();
		Stretch(component4);
		component4.offsetMin = new Vector2(1f, 1f);
		component4.offsetMax = new Vector2(-1f, -1f);
		return val.GetComponent<RectTransform>();
        }

        public static void EnsureNeonOutline(GameObject target, Color color, bool soft = false)
        {
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
            EnsureSoftShadow(target);
		if (!((UnityEngine.Object)(object)target == (UnityEngine.Object)null))
		{
			Outline component = target.GetComponent<Outline>();
			if (!((UnityEngine.Object)(object)component == (UnityEngine.Object)null))
			{
				component.effectColor = UIThemeConfig.BorderSubtle;
				component.effectDistance = new Vector2(1f, -1f);
				((Behaviour)component).enabled = soft;
			}
		}
        }

        public static void EnsureSoftShadow(GameObject target)
        {
            EnsureTactileChrome(target, null, 0f);
        }

        public static void ClearChromeEffects(GameObject target)
        {
		if (!((UnityEngine.Object)(object)target == (UnityEngine.Object)null))
		{
			Outline[] components = target.GetComponents<Outline>();
			for (int i = 0; i < components.Length; i++)
			{
				((Behaviour)components[i]).enabled = false;
			}
			Shadow[] components2 = target.GetComponents<Shadow>();
			for (int j = 0; j < components2.Length; j++)
			{
				((Behaviour)components2[j]).enabled = false;
			}
		}
        }

        public static Text CreateScreenHeader(Transform parent, string title, string subtitle = null)
        {
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		Text text = CreateLabel(parent, "Title", title, 72, (TextAnchor)4);
		text.fontStyle = (FontStyle)1;
		text.color = LabelColor;
		text.resizeTextForBestFit = true;
		text.resizeTextMinSize = 40;
		text.resizeTextMaxSize = 140;
		PlaceExact(text.rectTransform, 0.1f, 0.62f, 0.9f, 0.74f);
		Transform val = parent.Find("TitleRule");
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)((Component)val).gameObject);
		}
            if (!string.IsNullOrEmpty(subtitle))
            {
			Transform val2 = parent.Find("Subtitle");
			Text text2 = ((!((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)) ? ((Component)val2).GetComponent<Text>() : CreateLabel(parent, "Subtitle", subtitle, 28, (TextAnchor)4));
			text2.text = subtitle;
			text2.color = MutedText;
			text2.fontStyle = (FontStyle)0;
			text2.resizeTextForBestFit = true;
			text2.resizeTextMinSize = 18;
			text2.resizeTextMaxSize = 32;
			PlaceExact(text2.rectTransform, 0.14f, 0.555f, 0.86f, 0.62f);
		}
		return text;
        }

        public static void AttachMenuIcon(Button button, string iconKey)
        {
		AttachRowMenuIcon(button, iconKey, withArrow: true);
	}

	public static void AttachRowMenuIcon(Button button, string iconKey, bool withArrow, float iconFigmaPx = 22f)
	{
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0229: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0313: Unknown result type (might be due to invalid IL or missing references)
		//IL_0348: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_035d: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return;
		}
		if (iconFigmaPx < 1f)
			iconFigmaPx = 22f;
		float num = FigmaPx(iconFigmaPx);
		float num2 = FigmaPx(24f);
		float num3 = FigmaPx(24f);
		float num4 = FigmaPx(28f);
		Transform val = ((Component)button).transform.Find("Face");
		Image image = (((UnityEngine.Object)(object)val != (UnityEngine.Object)null) ? ((Component)val).GetComponent<Image>() : ((Component)button).GetComponent<Image>());
		bool flag = (UnityEngine.Object)(object)image != (UnityEngine.Object)null && NearlyEqualColor(image.color, UIThemeConfig.ButtonAccent);
		Image image2 = EnsureChildImage(((Component)button).transform, "MenuIcon");
		((Component)image2).gameObject.SetActive(true);
		image2.raycastTarget = false;
		image2.preserveAspect = true;
		image2.sprite = FigmaMenuIcon(iconKey);
		image2.color = Color.white;
		image2.type = Image.Type.Simple;
		RectTransform rectTransform = image2.rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 0.5f);
		rectTransform.anchorMax = new Vector2(0f, 0.5f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(num, num);
		rectTransform.anchoredPosition = new Vector2(num2 + num * 0.5f, 0f);
		((Transform)rectTransform).localScale = Vector3.one;
		((Transform)rectTransform).localRotation = Quaternion.identity;
		((Component)image2).transform.SetAsLastSibling();
		if (withArrow)
		{
			Image image3 = EnsureChildImage(((Component)button).transform, "MenuArrow");
			((Component)image3).gameObject.SetActive(true);
			image3.raycastTarget = false;
			image3.preserveAspect = true;
			image3.sprite = FigmaMenuIcon(flag ? "arrow_white" : "arrow_dark");
			image3.color = Color.white;
			image3.type = Image.Type.Simple;
			RectTransform rectTransform2 = image3.rectTransform;
			rectTransform2.anchorMin = new Vector2(1f, 0.5f);
			rectTransform2.anchorMax = new Vector2(1f, 0.5f);
			rectTransform2.pivot = new Vector2(0.5f, 0.5f);
			rectTransform2.sizeDelta = new Vector2(num3, num3);
			rectTransform2.anchoredPosition = new Vector2(0f - (num4 + num3 * 0.5f), 0f);
			((Transform)rectTransform2).localScale = Vector3.one;
			((Transform)rectTransform2).localRotation = Quaternion.identity;
			((Component)image3).transform.SetAsLastSibling();
            }
            else
            {
			Transform val2 = ((Component)button).transform.Find("MenuArrow");
			if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
			{
				((Component)val2).gameObject.SetActive(false);
			}
		}
		Color color = (flag ? UIThemeConfig.TextOnAccent : UIThemeConfig.TextPrimary);
		Text componentInChildren = ((Component)button).GetComponentInChildren<Text>(true);
		string text = (((UnityEngine.Object)(object)componentInChildren != (UnityEngine.Object)null) ? componentInChildren.text : ((UnityEngine.Object)button).name);
		// MiddleLeft: geometric vertical center (Midline reads high on Cyrillic caps).
		TextMeshProUGUI textMeshProUGUI = EnsureFigmaButtonCaption(button, text, 20f, FontWeight.SemiBold, color, TextAlignmentOptions.Left);
		if (!((UnityEngine.Object)(object)textMeshProUGUI == (UnityEngine.Object)null))
		{
			float num5 = num2 + num + FigmaPx(16f);
			RectTransform rectTransform3 = textMeshProUGUI.rectTransform;
			rectTransform3.anchorMin = Vector2.zero;
			rectTransform3.anchorMax = Vector2.one;
			rectTransform3.pivot = new Vector2(0.5f, 0.5f);
			// Equal top/bottom insets — asymmetric padding made Offline read low.
			var vPad = FigmaPx(8f);
			rectTransform3.offsetMin = new Vector2(num5, vPad);
			rectTransform3.offsetMax = new Vector2(withArrow ? (0f - (num4 + num3 + FigmaPx(8f))) : (0f - FigmaPx(24f)), 0f - vPad);
			((Transform)rectTransform3).localScale = Vector3.one;
			((Transform)rectTransform3).localRotation = Quaternion.identity;
			textMeshProUGUI.alignment = TextAlignmentOptions.Left;
			textMeshProUGUI.transform.SetAsLastSibling();
		}
	}

	public static void AttachTileMenuIcon(Button button, string iconKey, float labelFigmaPx = 13f)
	{
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		if (!((UnityEngine.Object)(object)button == (UnityEngine.Object)null))
		{
			float num = FigmaPx(26f);
			float num2 = FigmaPx(24f);
			Transform val = ((Component)button).transform.Find("MenuArrow");
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
			{
				((Component)val).gameObject.SetActive(false);
			}
			Image image = EnsureChildImage(((Component)button).transform, "MenuIcon");
			image.raycastTarget = false;
			image.preserveAspect = true;
			image.sprite = FigmaMenuIcon(iconKey);
			image.color = Color.white;
			image.type = Image.Type.Simple;
			RectTransform rectTransform = image.rectTransform;
			rectTransform.anchorMin = new Vector2(0.5f, 1f);
			rectTransform.anchorMax = new Vector2(0.5f, 1f);
			rectTransform.pivot = new Vector2(0.5f, 1f);
			rectTransform.sizeDelta = new Vector2(num, num);
			rectTransform.anchoredPosition = new Vector2(0f, 0f - num2);
			((Transform)rectTransform).localScale = Vector3.one;
			((Transform)rectTransform).localRotation = Quaternion.identity;
			((Component)image).transform.SetAsLastSibling();
			Text componentInChildren = ((Component)button).GetComponentInChildren<Text>(true);
			string text = (((UnityEngine.Object)(object)componentInChildren != (UnityEngine.Object)null) ? componentInChildren.text : ((UnityEngine.Object)button).name);
			TextMeshProUGUI textMeshProUGUI = EnsureFigmaButtonCaption(button, text, labelFigmaPx, FontWeight.SemiBold, UIThemeConfig.TextPrimary, TextAlignmentOptions.Center);
			if (!((UnityEngine.Object)(object)textMeshProUGUI == (UnityEngine.Object)null))
			{
				RectTransform rectTransform2 = textMeshProUGUI.rectTransform;
				// Caption band under the icon with L/R/B gutters.
				// Keep top inset modest — FigmaPx(78) + bottom pad collapsed the rect below one line height.
				rectTransform2.anchorMin = new Vector2(0.07f, 0f);
				rectTransform2.anchorMax = new Vector2(0.93f, 1f);
				rectTransform2.pivot = new Vector2(0.5f, 0.5f);
				rectTransform2.offsetMin = new Vector2(0f, FigmaPx(10f));
				rectTransform2.offsetMax = new Vector2(0f, 0f - FigmaPx(54f));
				((Transform)rectTransform2).localScale = Vector3.one;
				((Transform)rectTransform2).localRotation = Quaternion.identity;
				textMeshProUGUI.alignment = TextAlignmentOptions.Center;
				textMeshProUGUI.overflowMode = TextOverflowModes.Ellipsis;
				textMeshProUGUI.textWrappingMode = TextWrappingModes.NoWrap;
				textMeshProUGUI.transform.SetAsLastSibling();
			}
		}
	}

	private static Image EnsureChildImage(Transform parent, string name)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		Transform val = parent.Find(name);
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			((Component)val).gameObject.SetActive(true);
			return ((Component)val).GetComponent<Image>();
		}
		GameObject val2 = new GameObject(name, new System.Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		})
		{
			layer = ((Component)parent).gameObject.layer
		};
		val2.transform.SetParent(parent, false);
		return val2.GetComponent<Image>();
	}

	private static bool NearlyEqualColor(Color a, Color b)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		if (Mathf.Abs(a.r - b.r) < 0.04f && Mathf.Abs(a.g - b.g) < 0.04f)
		{
			return Mathf.Abs(a.b - b.b) < 0.04f;
		}
		return false;
        }

        private static Sprite MenuBackdropSprite()
        {
		MainMenuScreen mainMenuScreen = UnityEngine.Object.FindAnyObjectByType<MainMenuScreen>((FindObjectsInactive)1);
		if (!((UnityEngine.Object)(object)mainMenuScreen != (UnityEngine.Object)null))
		{
			return null;
		}
		return mainMenuScreen.MenuBackdropSprite;
        }

        public static void RepairCanvas(Canvas canvas)
        {
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)canvas == (UnityEngine.Object)null)
		{
                return;
		}
		RectTransform component = ((Component)canvas).GetComponent<RectTransform>();
		if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
		{
			Vector3 localScale = ((Transform)component).localScale;
			if (localScale.sqrMagnitude < 0.001f)
			{
				((Transform)component).localScale = Vector3.one;
				component.anchorMin = Vector2.zero;
				component.anchorMax = Vector2.one;
				component.pivot = new Vector2(0.5f, 0.5f);
				component.offsetMin = Vector2.zero;
				component.offsetMax = Vector2.zero;
			}
		}
            FitCanvas(canvas);
        }

        public static void FitCanvas(Canvas canvas)
        {
		if ((UnityEngine.Object)(object)canvas == (UnityEngine.Object)null)
		{
                return;
		}

		CanvasScaler component = ((Component)canvas).GetComponent<CanvasScaler>();
		if ((UnityEngine.Object)(object)component == (UnityEngine.Object)null)
		{
			RepairOverlayCanvas(canvas);
                return;
		}

		bool landscape = Screen.width > Screen.height;
		Vector2 targetRef = landscape ? new Vector2(1920f, 1080f) : new Vector2(1080f, 2172f);
		float targetMatch = landscape ? 0.5f : 0f;
		bool alreadyFitted = component.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
			&& component.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight
			&& component.referenceResolution == targetRef
			&& Mathf.Abs(component.matchWidthOrHeight - targetMatch) < 0.001f;

		if (!alreadyFitted)
		{
			component.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			component.referenceResolution = targetRef;
			component.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
			component.matchWidthOrHeight = targetMatch;
		}

		RepairOverlayCanvas(canvas);
        }

        public static Text CreateLabel(Transform parent, string name, string value, int fontSize, TextAnchor alignment)
        {
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name, new System.Type[2]
		{
			typeof(RectTransform),
			typeof(Text)
		})
		{
			layer = ((Component)parent).gameObject.layer
		};
		val.transform.SetParent(parent, false);
		Text component = val.GetComponent<Text>();
		component.font = Font;
		component.text = value ?? string.Empty;
		component.fontSize = fontSize;
		component.alignment = alignment;
		component.color = LabelColor;
		component.horizontalOverflow = (HorizontalWrapMode)1;
		component.verticalOverflow = (VerticalWrapMode)1;
		component.raycastTarget = false;
		return component;
	}

	public static TextMeshProUGUI CreateTmpLabel(Transform parent, string name, string value, float fontSize, TextAlignmentOptions alignment)
	{
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)parent == (UnityEngine.Object)null)
		{
			return null;
		}
		Transform val = parent.Find(name);
		TextMeshProUGUI textMeshProUGUI;
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			textMeshProUGUI = ((Component)val).GetComponent<TextMeshProUGUI>();
			if ((UnityEngine.Object)(object)textMeshProUGUI == (UnityEngine.Object)null)
			{
				textMeshProUGUI = ((Component)val).gameObject.AddComponent<TextMeshProUGUI>();
			}
		}
		else
		{
			GameObject val2 = new GameObject(name, new System.Type[1] { typeof(RectTransform) })
			{
				layer = ((Component)parent).gameObject.layer
			};
			val2.transform.SetParent(parent, false);
			textMeshProUGUI = val2.AddComponent<TextMeshProUGUI>();
		}
		return StyleFigmaTmp(textMeshProUGUI, value, fontSize * 0.40925926f, FontWeight.Regular, LabelColor, alignment);
        }

        public static Button CreateButton(Transform parent, string label)
        {
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Expected Obj, but got Unknown
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = (((UnityEngine.Object)(object)UiPrefabCatalog.Active != (UnityEngine.Object)null) ? UiPrefabCatalog.Active.btnSecondary : null);
		GameObject val2;
		Button button;
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			val2 = InstantiateControl(val, parent, string.IsNullOrWhiteSpace(label) ? "Button" : label);
			button = val2.GetComponent<Button>();
			if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
			{
				button = val2.AddComponent<Button>();
			}
			EnsureFigmaButtonCaption(button, label ?? string.Empty, 17f, FontWeight.Bold, GlassTextColor, TextAlignmentOptions.Center);
			StyleGlass(button);
			return button;
		}
		val2 = new GameObject(string.IsNullOrWhiteSpace(label) ? "Button" : label, new System.Type[3]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(Button)
		});
		if ((UnityEngine.Object)(object)parent != (UnityEngine.Object)null)
		{
			val2.layer = ((Component)parent).gameObject.layer;
			val2.transform.SetParent(parent, false);
		}
		Image component = val2.GetComponent<Image>();
		component.sprite = RoundSprite;
		component.type = Image.Type.Sliced;
		component.color = GlassColor;
		button = val2.GetComponent<Button>();
		ColorBlock colors = button.colors;
            colors.fadeDuration = 0.08f;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.9f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            button.colors = colors;
		EnsureFigmaButtonCaption(button, label ?? string.Empty, 17f, FontWeight.Bold, GlassTextColor, TextAlignmentOptions.Center);
            StyleGlass(button);
            return button;
        }

	public static Button CreatePrimaryButton(Transform parent, string label)
	{
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = (((UnityEngine.Object)(object)UiPrefabCatalog.Active != (UnityEngine.Object)null) ? UiPrefabCatalog.Active.btnPrimary : null);
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			GameObject val2 = InstantiateControl(val, parent, string.IsNullOrWhiteSpace(label) ? "BtnPrimary" : label);
			Button button = val2.GetComponent<Button>() ?? val2.AddComponent<Button>();
			EnsureFigmaButtonCaption(button, label ?? string.Empty, 17f, FontWeight.Bold, AccentTextColor, TextAlignmentOptions.Center);
			StylePill(button);
			return button;
		}
		Button button2 = CreateButton(parent, label);
		StylePill(button2);
		return button2;
	}

	/// <summary>Figma «Button / Записать» (71:5) — separate from blue primary pills.</summary>
	public static Button CreateCommitButton(Transform parent, string label = null)
	{
		if (string.IsNullOrWhiteSpace(label))
		{
			label = GameText.Get("ui.gameplay.commit");
		}

		var catalog = UiPrefabCatalog.Active;
		var prefab = catalog != null ? catalog.btnCommit : null;
		Button button;
		if (prefab != null)
		{
			var go = InstantiateControl(prefab, parent, "BtnCommit");
			button = go.GetComponent<Button>() ?? go.AddComponent<Button>();
		}
		else
		{
			button = CreateButton(parent, label);
			button.gameObject.name = "BtnCommit";
		}

		CommitButtonChrome.Apply(button, string.IsNullOrWhiteSpace(label) ? GameText.Get("ui.gameplay.commit") : label);
		return button;
	}

	public static GameObject InstantiateControl(GameObject prefab, Transform parent, string name = null, bool activate = true)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected Obj, but got Unknown
		if ((UnityEngine.Object)(object)prefab == (UnityEngine.Object)null)
		{
			return null;
		}
		GameObject val = new GameObject("Yahtzee.InstantiateHolder");
		((UnityEngine.Object)val).hideFlags = (HideFlags)61;
		val.SetActive(false);
		GameObject val2 = UnityEngine.Object.Instantiate<GameObject>(prefab, val.transform, false);
		if (!string.IsNullOrEmpty(name))
		{
			((UnityEngine.Object)val2).name = name;
		}
		val2.SetActive(false);
		if ((UnityEngine.Object)(object)parent != (UnityEngine.Object)null)
		{
			val2.transform.SetParent(parent, false);
			val2.layer = ((Component)parent).gameObject.layer;
		}
		else
		{
			val2.transform.SetParent((Transform)null, false);
		}
		UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)val);
		if (activate)
		{
			val2.SetActive(true);
		}
		return val2;
	}

	private static Button InstantiateButtonPrefab(GameObject prefab, Transform parent, string name, string label, float captionSize, FontWeight weight, Color captionColor, Action<Button> style)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)prefab == (UnityEngine.Object)null)
		{
			return null;
		}
		GameObject val = InstantiateControl(prefab, parent, name);
		Button button = val.GetComponent<Button>() ?? val.AddComponent<Button>();
		EnsureFigmaButtonCaption(button, label ?? string.Empty, captionSize, weight, captionColor, TextAlignmentOptions.Center);
		style?.Invoke(button);
		return button;
	}

	public static Button CreateMenuRow(Transform parent, string label)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		Button button = InstantiateButtonPrefab(((UnityEngine.Object)(object)active != (UnityEngine.Object)null) ? active.btnMenuRow : null, parent, string.IsNullOrWhiteSpace(label) ? "BtnMenuRow" : label, label, 17f, FontWeight.Bold, GlassTextColor, StyleGlass);
		if ((UnityEngine.Object)(object)button != (UnityEngine.Object)null)
		{
			ClearMenuRowChrome(button);
			return button;
		}
		button = CreateButton(parent, label);
		LayoutElement layoutElement = ((Component)button).gameObject.GetComponent<LayoutElement>() ?? ((Component)button).gameObject.AddComponent<LayoutElement>();
		layoutElement.minHeight = 72f;
		layoutElement.preferredHeight = 72f;
		return button;
	}

	public static void ClearMenuRowChrome(Button button)
	{
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		if (!((UnityEngine.Object)(object)button == (UnityEngine.Object)null))
		{
			Transform val = ((Component)button).transform.Find("MenuIcon");
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
			{
				((Component)val).gameObject.SetActive(false);
			}
			Transform val2 = ((Component)button).transform.Find("MenuArrow");
			if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
			{
				((Component)val2).gameObject.SetActive(false);
			}
			TextMeshProUGUI componentInChildren = ((Component)button).GetComponentInChildren<TextMeshProUGUI>(true);
			if (!((UnityEngine.Object)(object)componentInChildren == (UnityEngine.Object)null))
			{
				componentInChildren.alignment = TextAlignmentOptions.Center;
				RectTransform rectTransform = componentInChildren.rectTransform;
				rectTransform.anchorMin = Vector2.zero;
				rectTransform.anchorMax = Vector2.one;
				rectTransform.offsetMin = new Vector2(FigmaPx(24f), FigmaPx(8f));
				rectTransform.offsetMax = new Vector2(0f - FigmaPx(24f), 0f - FigmaPx(8f));
				((Transform)rectTransform).localScale = Vector3.one;
			}
		}
	}

	public static Button CreateMenuTile(Transform parent, string label)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		Button button = InstantiateButtonPrefab(((UnityEngine.Object)(object)active != (UnityEngine.Object)null) ? active.btnMenuTile : null, parent, string.IsNullOrWhiteSpace(label) ? "BtnMenuTile" : label, label, 13f, FontWeight.SemiBold, GlassTextColor, StyleMenuTile);
		if ((UnityEngine.Object)(object)button != (UnityEngine.Object)null)
		{
			return button;
		}
		button = CreateButton(parent, label);
		StyleMenuTile(button);
		LayoutElement layoutElement = ((Component)button).gameObject.GetComponent<LayoutElement>() ?? ((Component)button).gameObject.AddComponent<LayoutElement>();
		float minWidth = (layoutElement.preferredWidth = 160f);
		layoutElement.minWidth = minWidth;
		minWidth = (layoutElement.preferredHeight = 160f);
		layoutElement.minHeight = minWidth;
		return button;
	}

	public static Button CreateDestructiveButton(Transform parent, string label)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		Button button = InstantiateButtonPrefab(((UnityEngine.Object)(object)active != (UnityEngine.Object)null) ? active.btnDestructive : null, parent, string.IsNullOrWhiteSpace(label) ? "BtnDestructive" : label, label, 17f, FontWeight.Bold, UIThemeConfig.ButtonDangerText, StyleDestructive);
		if ((UnityEngine.Object)(object)button != (UnityEngine.Object)null)
		{
			return button;
		}
		Button button2 = CreateButton(parent, label);
		StyleDestructive(button2);
		return button2;
	}

	public static Button CreateHomeButton(Transform parent)
	{
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.btnHome != (UnityEngine.Object)null)
		{
			GameObject val = InstantiateControl(active.btnHome, parent, "BtnHome");
			Button button = val.GetComponent<Button>() ?? val.AddComponent<Button>();
			LayoutHomeButton(button);
			return button;
		}
		Button button2 = CreateButton(parent, string.Empty);
		((UnityEngine.Object)((Component)button2).gameObject).name = "BtnHome";
		StyleGlass(button2);
		LayoutHomeButton(button2);
		return button2;
	}

	public static Button CreateRollButton(Transform parent, string label = null)
	{
		if (string.IsNullOrEmpty(label))
		{
			label = GameText.Get("ui.gameplay.reroll");
		}

		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.btnRoll != (UnityEngine.Object)null)
		{
			GameObject val = InstantiateControl(active.btnRoll, parent, "BtnRoll");
			Button button = val.GetComponent<Button>() ?? val.AddComponent<Button>();
			LayoutRollButton(button, label, "1/3");
			return button;
		}
		Button button2 = CreatePrimaryButton(parent, label);
		((UnityEngine.Object)((Component)button2).gameObject).name = "BtnRoll";
		LayoutRollButton(button2, label, "1/3");
		return button2;
	}

	public static void LayoutHomeButton(Button button)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		if (!((UnityEngine.Object)(object)button == (UnityEngine.Object)null))
		{
			TextMeshProUGUI buttonCaptionTmp = GetButtonCaptionTmp(button);
			if ((UnityEngine.Object)(object)buttonCaptionTmp != (UnityEngine.Object)null)
			{
				((Component)buttonCaptionTmp).gameObject.SetActive(false);
			}
			Transform val = ((Component)button).transform.Find("IconHome");
			Image component;
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				GameObject val2 = new GameObject("IconHome", new System.Type[2]
				{
					typeof(RectTransform),
					typeof(Image)
				})
				{
					layer = ((Component)button).gameObject.layer
				};
				val2.transform.SetParent(((Component)button).transform, false);
				component = val2.GetComponent<Image>();
			}
			else
			{
				component = ((Component)val).GetComponent<Image>();
			}
			if ((UnityEngine.Object)(object)component.sprite == (UnityEngine.Object)null)
			{
				component.sprite = FigmaMenuIcon("game_home");
			}
			component.preserveAspect = true;
			component.raycastTarget = false;
			component.color = Color.white;
			RectTransform rectTransform = component.rectTransform;
			Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(0.5f, 0.5f);
			rectTransform.sizeDelta = new Vector2(22.5f, 20f);
			rectTransform.anchoredPosition = Vector2.zero;
			((Component)component).transform.SetAsLastSibling();
		}
	}

	public static TextMeshProUGUI LayoutRollButton(Button button, string caption, string rollsText)
	{
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0400: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0309: Unknown result type (might be due to invalid IL or missing references)
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_04eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0509: Unknown result type (might be due to invalid IL or missing references)
		//IL_051e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0528: Unknown result type (might be due to invalid IL or missing references)
		//IL_0553: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return null;
		}
		StylePill(button);
		ApplyFooterButtonRounding(button);
		Transform val = EnsureRollContent(((Component)button).transform);
		Transform val2 = val.Find("DiceIcon");
		Image component;
		if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
		{
			Transform val3 = ((Component)button).transform.Find("DiceIcon");
			if ((UnityEngine.Object)(object)val3 != (UnityEngine.Object)null)
			{
				val3.SetParent(val, false);
				val2 = val3;
				component = ((Component)val3).GetComponent<Image>();
			}
			else
			{
				GameObject val4 = new GameObject("DiceIcon", new System.Type[3]
				{
					typeof(RectTransform),
					typeof(Image),
					typeof(LayoutElement)
				})
				{
					layer = ((Component)button).gameObject.layer
				};
				val4.transform.SetParent(val, false);
				val2 = val4.transform;
				component = val4.GetComponent<Image>();
			}
		}
		else
		{
			component = ((Component)val2).GetComponent<Image>();
		}
		if ((UnityEngine.Object)(object)((Component)component).GetComponent<LayoutElement>() == (UnityEngine.Object)null)
		{
			((Component)component).gameObject.AddComponent<LayoutElement>();
		}
		component.sprite = FigmaMenuIcon("game_roll");
		component.preserveAspect = true;
		component.raycastTarget = false;
		component.color = Color.white;
		component.type = Image.Type.Simple;
		LayoutElement component2 = ((Component)component).GetComponent<LayoutElement>();
		component2.preferredWidth = 21.25f;
		component2.preferredHeight = 25.5f;
		component2.minWidth = 21.25f;
		component2.minHeight = 25.5f;
		component2.flexibleWidth = 0f;
		component2.flexibleHeight = 0f;
		RectTransform rectTransform = component.rectTransform;
		((Transform)rectTransform).localScale = Vector3.one;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(21.25f, 25.5f);
		TextMeshProUGUI textMeshProUGUI = EnsureFigmaButtonCaption(button, string.IsNullOrEmpty(caption) ? GameText.Get("ui.gameplay.reroll") : caption, 17f, FontWeight.Bold, AccentTextColor, TextAlignmentOptions.Center);
		if ((UnityEngine.Object)(object)textMeshProUGUI != (UnityEngine.Object)null)
		{
			if ((UnityEngine.Object)(object)textMeshProUGUI.transform.parent != (UnityEngine.Object)(object)val)
			{
				textMeshProUGUI.transform.SetParent(val, false);
			}
			textMeshProUGUI.enableAutoSizing = false;
			textMeshProUGUI.fontWeight = FontWeight.Bold;
			textMeshProUGUI.fontSize = 17f;
			textMeshProUGUI.fontSizeMin = 12f;
			textMeshProUGUI.fontSizeMax = 17f;
			textMeshProUGUI.alignment = TextAlignmentOptions.Center;
			textMeshProUGUI.enableWordWrapping = false;
			textMeshProUGUI.overflowMode = TextOverflowModes.Overflow;
			textMeshProUGUI.ForceMeshUpdate();
			LayoutElement layoutElement = ((Component)textMeshProUGUI).GetComponent<LayoutElement>() ?? ((Component)textMeshProUGUI).gameObject.AddComponent<LayoutElement>();
			layoutElement.preferredWidth = Mathf.Max(8f, textMeshProUGUI.preferredWidth + 2f);
			layoutElement.preferredHeight = 26f;
			layoutElement.flexibleWidth = 0f;
			layoutElement.flexibleHeight = 0f;
			RectTransform rectTransform2 = textMeshProUGUI.rectTransform;
			((Transform)rectTransform2).localScale = Vector3.one;
			anchorMin = (rectTransform2.anchorMax = new Vector2(0.5f, 0.5f));
			rectTransform2.anchorMin = anchorMin;
			rectTransform2.pivot = new Vector2(0.5f, 0.5f);
			rectTransform2.sizeDelta = new Vector2(layoutElement.preferredWidth, 26f);
		}
		Transform val7 = val.Find("RollsBadge");
		if ((UnityEngine.Object)(object)val7 == (UnityEngine.Object)null)
		{
			Transform val8 = ((Component)button).transform.Find("RollsBadge");
			if ((UnityEngine.Object)(object)val8 != (UnityEngine.Object)null)
			{
				val8.SetParent(val, false);
				val7 = val8;
			}
			else
			{
				GameObject val9 = new GameObject("RollsBadge", new System.Type[5]
				{
					typeof(RectTransform),
					typeof(Image),
					typeof(LayoutElement),
					typeof(HorizontalLayoutGroup),
					typeof(ContentSizeFitter)
				})
				{
					layer = ((Component)button).gameObject.layer
				};
				val9.transform.SetParent(val, false);
				val7 = val9.transform;
			}
		}
		Image component3 = ((Component)val7).GetComponent<Image>();
		component3.color = new Color(1f, 1f, 1f, 0.12f);
		component3.raycastTarget = false;
		EnsureRoundedImage(((Component)component3).gameObject).Configure(12f, 44, 24, fullPill: true);
		HorizontalLayoutGroup component4 = ((Component)val7).GetComponent<HorizontalLayoutGroup>();
		if ((UnityEngine.Object)(object)component4 != (UnityEngine.Object)null)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy((UnityEngine.Object)(object)component4);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)component4);
			}
		}
		ContentSizeFitter component5 = ((Component)val7).GetComponent<ContentSizeFitter>();
		if ((UnityEngine.Object)(object)component5 != (UnityEngine.Object)null)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy((UnityEngine.Object)(object)component5);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)component5);
			}
		}
		LayoutElement layoutElement2 = ((Component)val7).GetComponent<LayoutElement>() ?? ((Component)val7).gameObject.AddComponent<LayoutElement>();
		layoutElement2.minWidth = 44f;
		layoutElement2.preferredWidth = 44f;
		layoutElement2.minHeight = 24f;
		layoutElement2.preferredHeight = 24f;
		layoutElement2.flexibleWidth = 0f;
		layoutElement2.flexibleHeight = 0f;
		RectTransform component6 = ((Component)val7).GetComponent<RectTransform>();
		anchorMin = (component6.anchorMax = new Vector2(0.5f, 0.5f));
		component6.anchorMin = anchorMin;
		component6.pivot = new Vector2(0.5f, 0.5f);
		component6.sizeDelta = new Vector2(44f, 24f);
		((Transform)component6).localScale = Vector3.one;
		TextMeshProUGUI textMeshProUGUI2 = CreateFigmaLabel(val7, "Label", string.IsNullOrEmpty(rollsText) ? "1/3" : rollsText, 14f, FontWeight.Bold, AccentTextColor, TextAlignmentOptions.Center);
		textMeshProUGUI2.enableAutoSizing = false;
		textMeshProUGUI2.fontWeight = FontWeight.Bold;
		textMeshProUGUI2.fontSize = 14f;
		textMeshProUGUI2.fontSizeMin = 10f;
		textMeshProUGUI2.fontSizeMax = 14f;
		textMeshProUGUI2.enableWordWrapping = false;
		LayoutElement component7 = ((Component)textMeshProUGUI2).GetComponent<LayoutElement>();
		if ((UnityEngine.Object)(object)component7 != (UnityEngine.Object)null)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy((UnityEngine.Object)(object)component7);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)component7);
			}
		}
		Stretch(textMeshProUGUI2.rectTransform);
		val2.SetSiblingIndex(0);
		if ((UnityEngine.Object)(object)textMeshProUGUI != (UnityEngine.Object)null)
		{
			textMeshProUGUI.transform.SetSiblingIndex(1);
		}
		val7.SetSiblingIndex(2);
		((Component)val).GetComponent<HorizontalLayoutGroup>().spacing = 12f;
		UiRollButtonFit uiRollButtonFit = ((Component)button).GetComponent<UiRollButtonFit>() ?? ((Component)button).gameObject.AddComponent<UiRollButtonFit>();
		uiRollButtonFit.Bind((RectTransform)(object)((val is RectTransform) ? val : null), component, textMeshProUGUI, (RectTransform)(object)((val7 is RectTransform) ? val7 : null), textMeshProUGUI2);
		Transform transform = ((Component)button).transform;
		LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)(object)((transform is RectTransform) ? transform : null));
		uiRollButtonFit.Fit(force: true);
		return textMeshProUGUI2;
	}

	private static Transform EnsureRollContent(Transform button)
	{
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Expected Obj, but got Unknown
		Transform val = button.Find("Content");
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			EnsureRollContentComponents(((Component)val).gameObject);
			return val;
		}
		GameObject val2 = new GameObject("Content", new System.Type[4]
		{
			typeof(RectTransform),
			typeof(HorizontalLayoutGroup),
			typeof(ContentSizeFitter),
			typeof(LayoutElement)
		})
		{
			layer = ((Component)button).gameObject.layer
		};
		val2.transform.SetParent(button, false);
		EnsureRollContentComponents(val2);
		return val2.transform;
	}

	private static void EnsureRollContentComponents(GameObject go)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected Obj, but got Unknown
		RectTransform component = go.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 0.5f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0.5f, 0.5f);
		component.anchoredPosition = Vector2.zero;
		((Transform)component).localScale = Vector3.one;
		HorizontalLayoutGroup horizontalLayoutGroup = go.GetComponent<HorizontalLayoutGroup>() ?? go.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.spacing = 12f;
		horizontalLayoutGroup.childAlignment = (TextAnchor)4;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.padding = new RectOffset(0, 0, 0, 0);
		ContentSizeFitter contentSizeFitter = go.GetComponent<ContentSizeFitter>() ?? go.AddComponent<ContentSizeFitter>();
		contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
		contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		(go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>()).ignoreLayout = true;
	}

	public static void ApplyFooterButtonRounding(Button button, float cornerRadius = 20f)
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return;
		}
		Image component = ((Component)button).GetComponent<Image>();
		if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
		{
			UiRoundedImage component2 = ((Component)component).GetComponent<UiRoundedImage>();
			if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
			{
				if (Application.isPlaying)
				{
					UnityEngine.Object.Destroy((UnityEngine.Object)(object)component2);
				}
				else
				{
					UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)component2);
				}
			}
			component.sprite = PilotButtonSprite;
			component.type = Image.Type.Sliced;
			component.pixelsPerUnitMultiplier = 1f;
			component.color = Color.clear;
		}
		Transform val = ((Component)button).transform.Find("Face");
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null && (UnityEngine.Object)(object)((Component)val).GetComponent<Image>() != (UnityEngine.Object)null)
		{
			EnsureRoundedImage(((Component)val).gameObject).Configure(cornerRadius);
		}
		Transform val2 = ((Component)button).transform.Find("DepthLedge");
		if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null && (UnityEngine.Object)(object)((Component)val2).GetComponent<Image>() != (UnityEngine.Object)null)
		{
			EnsureRoundedImage(((Component)val2).gameObject).Configure(cornerRadius);
		}
	}

	public static UiRoundedImage EnsureRoundedImage(GameObject go)
	{
		if ((UnityEngine.Object)(object)go == (UnityEngine.Object)null)
		{
			return null;
		}
		UiRoundedImage uiRoundedImage = go.GetComponent<UiRoundedImage>();
		if ((UnityEngine.Object)(object)uiRoundedImage == (UnityEngine.Object)null)
		{
			uiRoundedImage = go.AddComponent<UiRoundedImage>();
		}
		return uiRoundedImage;
	}

	public static GameObject CreateScoreCell(Transform parent, string name = "ScoreCell")
	{
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.scoreCell != (UnityEngine.Object)null)
		{
			return InstantiateControl(active.scoreCell, parent, name);
		}
		return null;
	}

	public static GameObject CreateGameplayHeader(Transform parent)
	{
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.gameplayHeader != (UnityEngine.Object)null)
		{
			return InstantiateControl(active.gameplayHeader, parent, "Header");
		}
		return null;
	}

	public static GameObject CreateScorecard(Transform parent)
	{
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.scorecard != (UnityEngine.Object)null)
		{
			return InstantiateControl(active.scorecard, parent, "Scorecard");
		}
		return null;
	}

	public static GameObject CreateGameplayFooter(Transform parent)
	{
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.gameplayFooter != (UnityEngine.Object)null)
		{
			return InstantiateControl(active.gameplayFooter, parent, "Footer");
		}
		return null;
	}

	public static GameObject CreateOverlayCard(Transform parent, string name = "OverlayCard")
	{
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.overlayCard != (UnityEngine.Object)null)
		{
			return InstantiateControl(active.overlayCard, parent, name);
		}
		return null;
	}

	public static GameObject CreateBotDifficultyModal(Transform parent)
	{
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.botDifficultyModal != (UnityEngine.Object)null)
		{
			return InstantiateControl(active.botDifficultyModal, parent, "BotDifficulty");
		}
		return null;
	}

	public static GameObject CreateTurnHandoffModal(Transform parent)
	{
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.turnHandoffModal != (UnityEngine.Object)null)
		{
			return InstantiateControl(active.turnHandoffModal, parent, "TurnHandoff");
		}
		return null;
	}

	public static GameObject CreatePlayerChip(Transform parent, string name = "PlayerChip")
	{
		UiPrefabCatalog active = UiPrefabCatalog.Active;
		if ((UnityEngine.Object)(object)active != (UnityEngine.Object)null && (UnityEngine.Object)(object)active.playerChip != (UnityEngine.Object)null)
		{
			return InstantiateControl(active.playerChip, parent, name);
		}
		return null;
        }

        public static void StyleAccent(Button button)
        {
		StyleButton(button, ButtonRole.Primary, pill: false);
        }

        public static void StyleGlass(Button button)
        {
		StyleButton(button, ButtonRole.Secondary, pill: false);
        }

        public static void StylePill(Button button)
        {
		StyleButton(button, ButtonRole.Primary, pill: true);
        }

	/// <summary>Same capsule rounding as primary CTAs, with secondary (cream) face colors.</summary>
	public static void StyleSecondaryPill(Button button)
	{
		StyleButton(button, ButtonRole.Secondary, pill: true);
        }

        public static void StyleDestructive(Button button)
        {
		StyleButton(button, ButtonRole.Destructive, pill: false);
	}

	public static void StyleQuitLink(Button button)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_0280: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02db: Unknown result type (might be due to invalid IL or missing references)
		if (!((UnityEngine.Object)(object)button == (UnityEngine.Object)null))
		{
			Image component = ((Component)button).GetComponent<Image>();
			if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
			{
				component.sprite = SolidSprite;
				component.type = Image.Type.Simple;
				component.color = Color.clear;
			}
			SetDepthLedgeActive(button, active: false);
			Transform val = ((Component)button).transform.Find("Face");
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
			{
				((Component)val).gameObject.SetActive(false);
			}
			ClearChromeEffects(((Component)button).gameObject);
			Transform val2 = ((Component)button).transform.Find("MenuArrow");
			if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
			{
				((Component)val2).gameObject.SetActive(false);
			}
			float num = FigmaPx(18f);
			float num2 = FigmaPx(8f);
			Text componentInChildren = ((Component)button).GetComponentInChildren<Text>(true);
			string text = (((UnityEngine.Object)(object)componentInChildren != (UnityEngine.Object)null) ? componentInChildren.text : ((UnityEngine.Object)button).name);
			TextMeshProUGUI textMeshProUGUI = EnsureFigmaButtonCaption(button, text, 13f, FontWeight.Medium, QuitTextColor);
			float num3 = FigmaPx(90f);
			if ((UnityEngine.Object)(object)textMeshProUGUI != (UnityEngine.Object)null)
			{
				textMeshProUGUI.enableAutoSizing = false;
				textMeshProUGUI.fontSize = FigmaPx(13f);
				textMeshProUGUI.alignment = TextAlignmentOptions.MidlineLeft;
				textMeshProUGUI.ForceMeshUpdate();
				num3 = Mathf.Max(FigmaPx(40f), textMeshProUGUI.preferredWidth + 2f);
			}
			float num4 = num + num2 + num3;
			Image image = EnsureChildImage(((Component)button).transform, "MenuIcon");
			image.raycastTarget = false;
			image.preserveAspect = true;
			image.sprite = FigmaMenuIcon("quit");
			image.color = Color.white;
			image.type = Image.Type.Simple;
			RectTransform rectTransform = image.rectTransform;
			rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
			rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
			rectTransform.pivot = new Vector2(0.5f, 0.5f);
			rectTransform.sizeDelta = new Vector2(num, num);
			rectTransform.anchoredPosition = new Vector2((0f - num4) * 0.5f + num * 0.5f, 0f);
			((Transform)rectTransform).localScale = Vector3.one;
			((Transform)rectTransform).localRotation = Quaternion.identity;
			if ((UnityEngine.Object)(object)textMeshProUGUI != (UnityEngine.Object)null)
			{
				RectTransform rectTransform2 = textMeshProUGUI.rectTransform;
				rectTransform2.anchorMin = new Vector2(0.5f, 0.5f);
				rectTransform2.anchorMax = new Vector2(0.5f, 0.5f);
				rectTransform2.pivot = new Vector2(0.5f, 0.5f);
				rectTransform2.sizeDelta = new Vector2(num3, FigmaPx(24f));
				rectTransform2.anchoredPosition = new Vector2((0f - num4) * 0.5f + num + num2 + num3 * 0.5f, 0f);
				textMeshProUGUI.transform.SetAsLastSibling();
			}
			UiButtonPressMotion.Ensure(button);
			UiButtonPressMotion component2 = ((Component)button).GetComponent<UiButtonPressMotion>();
			if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
			{
				component2.BindRestFace(Color.clear, 2f);
			}
		}
        }

        public static void StylePrimary(Button button)
        {
		StyleButton(button, ButtonRole.Primary, pill: false);
        }

        public static void StyleSecondary(Button button)
        {
		StyleButton(button, ButtonRole.Secondary, pill: false);
	}

	public static Image CreateBadge(Transform parent, string name, bool coin)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name, new System.Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		})
		{
			layer = ((Component)parent).gameObject.layer
		};
		val.transform.SetParent(parent, false);
		Image component = val.GetComponent<Image>();
		if (coin)
		{
			Sprite val2 = FigmaMenuIcon("chest");
			component.sprite = (((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null) ? val2 : CoinSprite);
			component.color = (((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null) ? Color.white : CoinColor);
		}
		else
		{
			Sprite val3 = FigmaMenuIcon("trophy");
			component.sprite = (((UnityEngine.Object)(object)val3 != (UnityEngine.Object)null) ? val3 : DiamondSprite);
			component.color = (((UnityEngine.Object)(object)val3 != (UnityEngine.Object)null) ? Color.white : RatingColor);
		}
		component.raycastTarget = false;
		component.preserveAspect = true;
		return component;
	}

	public static void StyleGhostOutline(Button button)
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return;
		}
		Image component = ((Component)button).GetComponent<Image>();
		if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
		{
			component.sprite = MenuRoundSprite;
			component.type = Image.Type.Sliced;
			component.color = Color.clear;
			component.raycastTarget = true;
		}
		SetDepthLedgeActive(button, active: false);
		Color val = new Color(0.969f, 0.965f, 0.949f, 1f);
		Color color = new Color(0.78f, 0.8f, 0.76f, 0.55f);
		float num = FigmaPx(1f);
		Transform val2 = ((Component)button).transform.Find("GhostRim");
		Image component2;
		if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
		{
			GameObject val3 = new GameObject("GhostRim", new System.Type[2]
			{
				typeof(RectTransform),
				typeof(Image)
			})
			{
				layer = ((Component)button).gameObject.layer
			};
			val3.transform.SetParent(((Component)button).transform, false);
			val2 = val3.transform;
			component2 = val3.GetComponent<Image>();
			component2.raycastTarget = false;
		}
		else
		{
			component2 = ((Component)val2).GetComponent<Image>();
		}
		component2.sprite = MenuRoundSprite;
		component2.type = Image.Type.Sliced;
		component2.color = color;
		RectTransform rectTransform = component2.rectTransform;
		Stretch(rectTransform);
		rectTransform.offsetMin = new Vector2(0f - num, 0f - num);
		rectTransform.offsetMax = new Vector2(num, num);
		val2.SetAsFirstSibling();
		EnsureButtonFace(button, MenuRoundSprite, val);
		Transform val4 = ((Component)button).transform.Find("Face");
		if ((UnityEngine.Object)(object)val4 != (UnityEngine.Object)null)
		{
			val4.SetSiblingIndex(1);
			Image component3 = ((Component)val4).GetComponent<Image>();
			if ((UnityEngine.Object)(object)component3 != (UnityEngine.Object)null)
			{
				component3.sprite = MenuRoundSprite;
				component3.type = Image.Type.Sliced;
				component3.color = val;
				component3.raycastTarget = false;
			}
			Shadow component4 = ((Component)val4).GetComponent<Shadow>();
			if ((UnityEngine.Object)(object)component4 != (UnityEngine.Object)null)
			{
				((Behaviour)component4).enabled = false;
			}
			Outline component5 = ((Component)val4).GetComponent<Outline>();
			if ((UnityEngine.Object)(object)component5 != (UnityEngine.Object)null)
			{
				((Behaviour)component5).enabled = false;
			}
		}
		Transform val5 = ((Component)button).transform.Find("Rim");
		if ((UnityEngine.Object)(object)val5 != (UnityEngine.Object)null)
		{
			((Component)val5).gameObject.SetActive(false);
		}
		Text componentInChildren = ((Component)button).GetComponentInChildren<Text>(true);
		string text = (((UnityEngine.Object)(object)componentInChildren != (UnityEngine.Object)null) ? componentInChildren.text : ((UnityEngine.Object)button).name);
		TextMeshProUGUI textMeshProUGUI = EnsureFigmaButtonCaption(button, text, 15f, FontWeight.Medium, UIThemeConfig.TextMuted, TextAlignmentOptions.Center);
		if ((UnityEngine.Object)(object)textMeshProUGUI != (UnityEngine.Object)null)
		{
			RectTransform rectTransform2 = textMeshProUGUI.rectTransform;
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = Vector2.one;
			rectTransform2.offsetMin = new Vector2(FigmaPx(12f), FigmaPx(6f));
			rectTransform2.offsetMax = new Vector2(0f - FigmaPx(12f), 0f - FigmaPx(6f));
			textMeshProUGUI.transform.SetAsLastSibling();
		}
		UiButtonPressMotion.Ensure(button);
		UiButtonPressMotion component6 = ((Component)button).GetComponent<UiButtonPressMotion>();
		if ((UnityEngine.Object)(object)component6 != (UnityEngine.Object)null)
		{
			component6.BindRestFace(val, 2f);
		}
		if ((UnityEngine.Object)(object)val4 != (UnityEngine.Object)null)
		{
			Image component7 = ((Component)val4).GetComponent<Image>();
			if ((UnityEngine.Object)(object)component7 != (UnityEngine.Object)null)
			{
				component7.color = val;
			}
		}
	}

	public static Button CreateCoinsPlusButton(Transform parent)
	{
		var catalog = UiPrefabCatalog.Active;
		if (catalog != null && catalog.btnCoinsPlus != null)
		{
			var instance = InstantiateControl(catalog.btnCoinsPlus, parent, "CoinsPlus");
			var fromPrefab = instance != null ? instance.GetComponent<Button>() : null;
			if (fromPrefab != null)
			{
				EnsureCoinsPlusChrome(fromPrefab);
				return fromPrefab;
			}
		}

		return BuildCoinsPlusButton(parent);
	}

	/// <summary>Procedural fallback / prefab authoring source for BtnCoinsPlus.</summary>
	public static Button BuildCoinsPlusButton(Transform parent)
	{
		var go = new GameObject("CoinsPlus", typeof(RectTransform), typeof(Image), typeof(Button));
		if (parent != null)
		{
			go.layer = parent.gameObject.layer;
			go.transform.SetParent(parent, false);
		}

		var image = go.GetComponent<Image>();
		var button = go.GetComponent<Button>();
		button.targetGraphic = image;
		button.transition = Selectable.Transition.None;

		EnsureCoinsPlusChrome(button);
		return button;
	}

	/// <summary>
	/// Figma «Пополнить монеты» (28×28, r=10, fill #E8EDFC, plus 10×10 centered).
	/// SoftChipSprite is runtime-generated — always reapply; prefab cannot serialize it.
	/// </summary>
	public static void EnsureCoinsPlusChrome(Button button)
        {
            if (button == null)
                return;

		var face = button.targetGraphic as Image ?? button.GetComponent<Image>();
		if (face != null)
		{
			face.sprite = SoftChipSprite;
			face.type = Image.Type.Sliced;
			face.color = new Color(0.909804f, 0.929412f, 0.988235f, 1f);
			face.raycastTarget = true;
			button.targetGraphic = face;
		}

		var stale = button.transform.Find("Plus");
		if (stale != null && stale.GetComponent<Image>() == null)
		{
			UnityEngine.Object.Destroy(stale.gameObject);
			stale = null;
		}

		Image plusImage;
		if (stale == null)
		{
			var plusGo = new GameObject("Plus", typeof(RectTransform), typeof(Image));
			plusGo.layer = button.gameObject.layer;
			plusGo.transform.SetParent(button.transform, false);
			plusImage = plusGo.GetComponent<Image>();
		}
		else
		{
			plusImage = stale.GetComponent<Image>();
		}

		plusImage.raycastTarget = false;
		plusImage.preserveAspect = true;
		plusImage.sprite = FigmaMenuIcon("plus");
		plusImage.color = Color.white;
		plusImage.type = Image.Type.Simple;

		// Slightly larger than Figma's 10/28 so the glyph reads clearly on device.
		var chip = button.GetComponent<RectTransform>();
		var chipSide = chip != null ? Mathf.Min(chip.rect.width, chip.rect.height) : 0f;
		var plusSide = chipSide > 1f ? chipSide * (14f / 28f) : FigmaPx(14f);

		var plusRect = plusImage.rectTransform;
		plusRect.anchorMin = new Vector2(0.5f, 0.5f);
		plusRect.anchorMax = new Vector2(0.5f, 0.5f);
		plusRect.pivot = new Vector2(0.5f, 0.5f);
		plusRect.sizeDelta = new Vector2(plusSide, plusSide);
		plusRect.anchoredPosition = Vector2.zero;
		plusImage.transform.SetAsLastSibling();

		UiButtonPressMotion.Ensure(button);
		var feedback = button.GetComponent<UiButtonPressMotion>();
		if (feedback != null && face != null)
		{
			// Pale chip washes out with the default brighten — darken + nudge scale instead.
			feedback.BindRestFace(face.color, 1.5f, 0.90f, 1.06f);
		}
	}

	public static void InvalidatePilotSprites()
	{
		_pilotCellSprite = null;
		_pilotButtonSprite = null;
		_pilotPanelSprite = null;
		_circleSprite = null;
	}

	private static void StyleButton(Button button, ButtonRole role, bool pill)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		if (!((UnityEngine.Object)(object)button == (UnityEngine.Object)null))
		{
			Sprite sprite = (pill ? PillSprite : MenuRoundSprite);
			Image component = ((Component)button).GetComponent<Image>();
			Color val;
			Color color;
            Color? outlineColor;
			Color? val2;
			float num;
            switch (role)
            {
                case ButtonRole.Primary:
				val = UIThemeConfig.ButtonAccent;
				color = UIThemeConfig.TextOnAccent;
                    outlineColor = null;
				val2 = UIThemeConfig.ButtonAccentDepth;
				num = FigmaPx(5f);
                    break;
                case ButtonRole.Destructive:
				val = UIThemeConfig.ButtonDangerFace;
				color = UIThemeConfig.ButtonDangerText;
                    outlineColor = UIThemeConfig.ButtonDangerBorder;
				val2 = null;
				num = 0f;
                    break;
                default:
				val = UIThemeConfig.ButtonSecondaryFace;
				color = UIThemeConfig.ButtonSecondaryText;
				outlineColor = null;
				val2 = UIThemeConfig.ButtonSecondaryBorder;
				num = FigmaPx(5f);
                    break;
            }
			if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
			{
				component.sprite = sprite;
				component.type = Image.Type.Sliced;
				component.color = Color.clear;
			}
			if (val2.HasValue && num > 0.1f)
			{
				EnsureDepthLedge(button, sprite, val2.Value, num);
			}
			else
			{
				SetDepthLedgeActive(button, active: false);
			}
			EnsureButtonFace(button, sprite, val);
			DestroyChild(((Component)button).transform, "FigmaLabel");
			TextMeshProUGUI buttonCaptionTmp = GetButtonCaptionTmp(button);
			if ((UnityEngine.Object)(object)buttonCaptionTmp == (UnityEngine.Object)null)
			{
				Transform val3 = ((Component)button).transform.Find("Label");
				Text text = (((UnityEngine.Object)(object)val3 != (UnityEngine.Object)null) ? ((Component)val3).GetComponent<Text>() : null);
				string text2 = (((UnityEngine.Object)(object)text != (UnityEngine.Object)null) ? text.text : string.Empty);
				buttonCaptionTmp = EnsureFigmaButtonCaption(button, text2, 17f, FontWeight.Bold, color, TextAlignmentOptions.Center);
			}
			else
			{
				buttonCaptionTmp.color = color;
				((Component)buttonCaptionTmp).gameObject.SetActive(true);
				StripExtraButtonTmpCaptions(button, buttonCaptionTmp);
				buttonCaptionTmp.transform.SetAsLastSibling();
			}
			Transform val4 = ((Component)button).transform.Find("Rim");
			if ((UnityEngine.Object)(object)val4 != (UnityEngine.Object)null)
			{
				((Component)val4).gameObject.SetActive(false);
			}
			Transform val5 = ((Component)button).transform.Find("Glow");
			if ((UnityEngine.Object)(object)val5 != (UnityEngine.Object)null)
			{
				((Component)val5).gameObject.SetActive(false);
			}
			EnsureTactileChrome(((Component)button).gameObject, outlineColor, outlineColor.HasValue ? 1.75f : 0f);
			UiButtonPressMotion.Ensure(button);
			UiButtonPressMotion component2 = ((Component)button).GetComponent<UiButtonPressMotion>();
			if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
			{
				component2.BindRestFace(val, val2.HasValue ? Mathf.Max(2f, num - FigmaPx(1.5f)) : 3f);
			}
		}
	}

	private static void EnsureButtonFace(Button button, Sprite sprite, Color face)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		if (!((UnityEngine.Object)(object)button == (UnityEngine.Object)null))
		{
			Transform val = ((Component)button).transform.Find("Face");
			Image component;
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				GameObject val2 = new GameObject("Face", new System.Type[2]
				{
					typeof(RectTransform),
					typeof(Image)
				})
				{
					layer = ((Component)button).gameObject.layer
				};
				val2.transform.SetParent(((Component)button).transform, false);
				component = val2.GetComponent<Image>();
				component.raycastTarget = false;
			}
			else
			{
				((Component)val).gameObject.SetActive(true);
				component = ((Component)val).GetComponent<Image>();
			}
			UiRoundedImage component2 = ((Component)component).GetComponent<UiRoundedImage>();
			if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
			{
				// Reuse cached atlas when radius/size unchanged — avoid CreateRoundedSprite on every Show.
				component2.Apply(force: false);
			}
			else
			{
				component.sprite = sprite;
				component.type = Image.Type.Sliced;
			}
			component.color = face;
			Stretch(component.rectTransform);
			Transform val3 = ((Component)button).transform.Find("DepthLedge");
			int siblingIndex = (((UnityEngine.Object)(object)val3 != (UnityEngine.Object)null && ((Component)val3).gameObject.activeSelf) ? 1 : 0);
			((Component)component).transform.SetSiblingIndex(siblingIndex);
			LayoutElement layoutElement = ((Component)component).GetComponent<LayoutElement>();
			if ((UnityEngine.Object)(object)layoutElement == (UnityEngine.Object)null)
			{
				layoutElement = ((Component)component).gameObject.AddComponent<LayoutElement>();
			}
			layoutElement.ignoreLayout = true;
		}
	}

	public static void StyleMenuTile(Button button)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		StyleGlass(button);
		if (!((UnityEngine.Object)(object)button == (UnityEngine.Object)null))
		{
			Color buttonSecondaryBorder = UIThemeConfig.ButtonSecondaryBorder;
			buttonSecondaryBorder.a = 0.75f;
			EnsureDepthLedge(button, MenuRoundSprite, buttonSecondaryBorder, FigmaPx(3f));
			EnsureButtonFace(button, MenuRoundSprite, UIThemeConfig.ButtonSecondaryFace);
			UiButtonPressMotion component = ((Component)button).GetComponent<UiButtonPressMotion>();
			if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
			{
				component.BindRestFace(UIThemeConfig.ButtonSecondaryFace, FigmaPx(2f));
			}
		}
        }

        private static void EnsureDepthLedge(Button button, Sprite sprite, Color color, float depthPx)
        {
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		Transform val = ((Component)button).transform.Find("DepthLedge");
		Image component;
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			GameObject val2 = new GameObject("DepthLedge", new System.Type[2]
			{
				typeof(RectTransform),
				typeof(Image)
			})
			{
				layer = ((Component)button).gameObject.layer
			};
			val2.transform.SetParent(((Component)button).transform, false);
			val2.transform.SetAsFirstSibling();
			component = val2.GetComponent<Image>();
			component.raycastTarget = false;
            }
            else
            {
			((Component)val).gameObject.SetActive(true);
			component = ((Component)val).GetComponent<Image>();
		}
		UiRoundedImage component2 = ((Component)component).GetComponent<UiRoundedImage>();
		if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
		{
			component2.Apply(force: false);
		}
		else
		{
			component.sprite = sprite;
			component.type = Image.Type.Sliced;
		}
		component.color = color;
		LayoutElement layoutElement = ((Component)component).GetComponent<LayoutElement>();
		if ((UnityEngine.Object)(object)layoutElement == (UnityEngine.Object)null)
		{
			layoutElement = ((Component)component).gameObject.AddComponent<LayoutElement>();
		}
		layoutElement.ignoreLayout = true;
		RectTransform rectTransform = component.rectTransform;
		Stretch(rectTransform);
		rectTransform.offsetMin = new Vector2(0f, 0f - depthPx);
		rectTransform.offsetMax = new Vector2(0f, -1f);
        }

        private static void SetDepthLedgeActive(Button button, bool active)
        {
		Transform val = ((Component)button).transform.Find("DepthLedge");
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			((Component)val).gameObject.SetActive(active);
		}
        }

        public static void EnsureTactileChrome(GameObject target, Color? outlineColor, float outlinePx)
        {
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)target == (UnityEngine.Object)null)
		{
                return;
		}
		Shadow shadow = target.GetComponent<Shadow>();
		if ((UnityEngine.Object)(object)shadow == (UnityEngine.Object)null)
		{
                shadow = target.AddComponent<Shadow>();
		}
		shadow.effectColor = new Color(0.133f, 0.153f, 0.125f, 0.08f);
            shadow.effectDistance = new Vector2(0f, -3f);
            shadow.useGraphicAlpha = true;
		((Behaviour)shadow).enabled = true;
		Outline outline = target.GetComponent<Outline>();
            if (outlineColor.HasValue && outlinePx > 0.1f)
            {
			if ((UnityEngine.Object)(object)outline == (UnityEngine.Object)null)
			{
                    outline = target.AddComponent<Outline>();
			}
                outline.effectColor = outlineColor.Value;
			outline.effectDistance = new Vector2(outlinePx, 0f - outlinePx);
                outline.useGraphicAlpha = true;
			((Behaviour)outline).enabled = true;
            }
		else if ((UnityEngine.Object)(object)outline != (UnityEngine.Object)null)
            {
			((Behaviour)outline).enabled = false;
            }
        }

        private static void EnsureRim(Button button, Sprite sprite, Color color)
        {
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		Transform val = ((Component)button).transform.Find("Rim");
		Image component;
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			GameObject val2 = new GameObject("Rim", new System.Type[2]
			{
				typeof(RectTransform),
				typeof(Image)
			})
			{
				layer = ((Component)button).gameObject.layer
			};
			val2.transform.SetParent(((Component)button).transform, false);
			val2.transform.SetAsFirstSibling();
			component = val2.GetComponent<Image>();
			component.raycastTarget = false;
            }
            else
            {
			component = ((Component)val).GetComponent<Image>();
		}
		component.sprite = sprite;
		component.type = Image.Type.Sliced;
		component.color = color;
		RectTransform rectTransform = component.rectTransform;
		Stretch(rectTransform);
		rectTransform.offsetMin = new Vector2(-2f, -2f);
		rectTransform.offsetMax = new Vector2(2f, 2f);
	}

	private static Sprite MenuIcon(string key)
	{
		Sprite val = FigmaMenuIcon(key);
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			return val;
		}
		if (IconSprites.TryGetValue(key, out var value) && (UnityEngine.Object)(object)value != (UnityEngine.Object)null)
		{
			return value;
		}
		value = BuildMenuIcon(key);
		IconSprites[key] = value;
		return value;
	}

	public static Sprite FigmaMenuIcon(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return null;
		}
		if (FigmaIconSprites.TryGetValue(key, out var value) && (UnityEngine.Object)(object)value != (UnityEngine.Object)null)
		{
			return value;
		}
		string text = null;
		string text2;
		switch (key)
		{
		case "online":
		case "wifi":
			text2 = "UI/Menu/MainMenu/icon_online_play";
			break;
		case "offline":
		case "people":
			// Exported filename keeps the "ofline" spelling from Figma.
			text2 = "UI/Menu/MainMenu/icon_ofline_play";
			break;
		case "chest":
		case "money":
		case "wallet":
			text2 = "UI/Menu/MainHeader/icon_money";
			break;
		case "trophy":
		case "mmr":
		case "rating":
			text2 = "UI/Menu/MainHeader/icon_mmr";
			break;
		case "plus":
			text2 = "UI/Menu/icon_plus";
			break;
		case "settings":
			text2 = "UI/Menu/MainMenu/icon_settings";
			break;
		case "shop":
			text2 = "UI/Menu/MainMenu/icon_shop";
			break;
		case "custom":
		case "customs":
			text2 = "UI/Menu/MainMenu/icon_customs";
			break;
		case "quit":
			text2 = "UI/Menu/icon_quit";
			break;
		case "arrow":
		case "arrow_dark":
			text2 = "UI/Menu/icon_arrow_dark";
			break;
		case "arrow_white":
			text2 = "UI/Menu/icon_arrow_white";
			break;
		case "die_three":
			text2 = "UI/Menu/die_three";
			break;
		case "die_five":
			text2 = "UI/Menu/die_five";
			break;
		case "game_home":
		case "home_filled":
			text = "UI/Game/Svg/home";
			text2 = "UI/Game/Svg/home";
			break;
		case "game_roll":
		case "roll_dice":
			text2 = "UI/Game/Icons/icon_btn_roll";
			break;
		case "game_clock":
		case "timer":
		case "icon_timer":
			text2 = "UI/Menu/icon_timer";
			break;
		case "game_chance":
		case "chance_star":
			text = "UI/Game/Svg/chance_star";
			text2 = "UI/Game/Svg/chance_star";
			break;
		default:
			return null;
		}
		Sprite val = null;
		if (!string.IsNullOrEmpty(text))
		{
			Sprite[] array = Resources.LoadAll<Sprite>(text);
			if (array != null && array.Length != 0)
			{
				val = array[0];
			}
		}
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			val = Resources.Load<Sprite>(text2);
		}
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null && !string.IsNullOrEmpty(text2))
		{
			Sprite[] array2 = Resources.LoadAll<Sprite>(text2);
			if (array2 != null && array2.Length != 0)
			{
				val = array2[0];
			}
		}
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			switch (key)
			{
			case "online":
			case "wifi":
			case "offline":
			case "people":
			case "chest":
			case "trophy":
			{
				string key2;
				if (key == "online")
				{
					key2 = "wifi";
				}
				else
				{
					key2 = ((key == "offline") ? "people" : key);
				}
				val = BuildMenuIcon(key2);
				break;
			}
			}
		}
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			FigmaIconSprites[key] = val;
		}
		return val;
	}

	public static Sprite CreateRoundedSprite(int width, int height, int radius)
	{
		return CreateRoundedSprite(width, height, radius, radius, radius, radius);
	}

	/// <summary>
	/// Round-rect sprite with independent corners (texture Y=0 is bottom).
	/// Order: topLeft, topRight, bottomRight, bottomLeft — matches Figma TL/TR/BR/BL.
	/// </summary>
	public static Sprite CreateRoundedSprite(
		int width,
		int height,
		int radiusTopLeft,
		int radiusTopRight,
		int radiusBottomRight,
		int radiusBottomLeft)
	{
		width = Mathf.Max(8, width);
		height = Mathf.Max(8, height);
		var maxR = Mathf.Min(width, height) / 2;
		radiusTopLeft = Mathf.Clamp(radiusTopLeft, 0, maxR);
		radiusTopRight = Mathf.Clamp(radiusTopRight, 0, maxR);
		radiusBottomRight = Mathf.Clamp(radiusBottomRight, 0, maxR);
		radiusBottomLeft = Mathf.Clamp(radiusBottomLeft, 0, maxR);
		long key = ((long)width << 40)
			^ ((long)height << 28)
			^ ((long)radiusTopLeft << 21)
			^ ((long)radiusTopRight << 14)
			^ ((long)radiusBottomRight << 7)
			^ (uint)radiusBottomLeft;
		if (RoundedSpriteCache.TryGetValue(key, out var value) && (UnityEngine.Object)(object)value != (UnityEngine.Object)null)
		{
			return value;
		}
		value = BuildSprite(width, height, radiusTopLeft, radiusTopRight, radiusBottomRight, radiusBottomLeft);
		RoundedSpriteCache[key] = value;
		return value;
        }

        private static Sprite BuildSprite(int width, int height, int radius)
        {
		return BuildSprite(width, height, radius, radius, radius, radius);
	}

	private static Sprite BuildSprite(
		int width,
		int height,
		int radiusTopLeft,
		int radiusTopRight,
		int radiusBottomRight,
		int radiusBottomLeft)
	{
		width = Mathf.Max(8, width);
		height = Mathf.Max(8, height);
		var maxR = Mathf.Min(width, height) / 2;
		radiusTopLeft = Mathf.Clamp(radiusTopLeft, 0, maxR);
		radiusTopRight = Mathf.Clamp(radiusTopRight, 0, maxR);
		radiusBottomRight = Mathf.Clamp(radiusBottomRight, 0, maxR);
		radiusBottomLeft = Mathf.Clamp(radiusBottomLeft, 0, maxR);
		Texture2D val = new Texture2D(width, height, (TextureFormat)4, false);
		((Texture)val).wrapMode = (TextureWrapMode)1;
		((Texture)val).filterMode = (FilterMode)1;
		Color32[] array = new Color32[width * height];
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				float num = 0f;
				num += RoundCoverageCorners((float)j + 0.25f, (float)i + 0.25f, width, height, radiusTopLeft, radiusTopRight, radiusBottomRight, radiusBottomLeft);
				num += RoundCoverageCorners((float)j + 0.75f, (float)i + 0.25f, width, height, radiusTopLeft, radiusTopRight, radiusBottomRight, radiusBottomLeft);
				num += RoundCoverageCorners((float)j + 0.25f, (float)i + 0.75f, width, height, radiusTopLeft, radiusTopRight, radiusBottomRight, radiusBottomLeft);
				num += RoundCoverageCorners((float)j + 0.75f, (float)i + 0.75f, width, height, radiusTopLeft, radiusTopRight, radiusBottomRight, radiusBottomLeft);
				num *= 0.25f;
				array[i * width + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(num * 255f));
			}
		}
		val.SetPixels32(array);
		val.Apply(false, !Application.isEditor);
		MarkRuntimeTexture(val);
		// 9-slice borders must cover the largest radius on each edge (L,B,R,T).
		var borderL = Mathf.Max(radiusTopLeft, radiusBottomLeft);
		var borderB = Mathf.Max(radiusBottomLeft, radiusBottomRight);
		var borderR = Mathf.Max(radiusTopRight, radiusBottomRight);
		var borderT = Mathf.Max(radiusTopLeft, radiusTopRight);
		Vector4 val2 = new Vector4((float)borderL, (float)borderB, (float)borderR, (float)borderT);
		var sprite = Sprite.Create(val, new Rect(0f, 0f, (float)width, (float)height), new Vector2(0.5f, 0.5f), 100f, 0u, (SpriteMeshType)0, val2);
		MarkRuntimeSprite(sprite);
		return sprite;
	}

        /// <summary>
        /// Runtime atlases must never serialize into scenes/prefabs — otherwise SampleScene
        /// balloons with multi‑hundred‑MB _typelessdata blobs on every editor save.
        /// </summary>
        public static void MarkRuntimeTexture(Texture texture)
        {
	        if ((UnityEngine.Object)(object)texture == (UnityEngine.Object)null)
		        return;
	        ((UnityEngine.Object)texture).hideFlags = HideFlags.HideAndDontSave;
        }

        public static void MarkRuntimeSprite(Sprite sprite)
        {
	        if ((UnityEngine.Object)(object)sprite == (UnityEngine.Object)null)
		        return;
	        ((UnityEngine.Object)sprite).hideFlags = HideFlags.HideAndDontSave;
	        if ((UnityEngine.Object)(object)sprite.texture != (UnityEngine.Object)null)
		        MarkRuntimeTexture(sprite.texture);
        }

        private static Sprite BuildSolidSprite(int size)
        {
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Expected Obj, but got Unknown
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
            size = Mathf.Max(2, size);
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false);
		((Texture)val).wrapMode = (TextureWrapMode)1;
		((Texture)val).filterMode = (FilterMode)0;
		Color32[] array = new Color32[size * size];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
		}
		val.SetPixels32(array);
		val.Apply(false, true);
		MarkRuntimeTexture(val);
		var sprite = Sprite.Create(val, new Rect(0f, 0f, (float)size, (float)size), new Vector2(0.5f, 0.5f), 100f, 0u, (SpriteMeshType)0, Vector4.zero);
		MarkRuntimeSprite(sprite);
		return sprite;
	}

	private static float RoundCoverage(float px, float py, int width, int height, int radius)
	{
		return RoundCoverageCorners(px, py, width, height, radius, radius, radius, radius);
	}

	/// <summary>Texture space: y=0 bottom. Radii are TL/TR/BR/BL in Figma order.</summary>
	private static float RoundCoverageCorners(
		float px,
		float py,
		int width,
		int height,
		int radiusTopLeft,
		int radiusTopRight,
		int radiusBottomRight,
		int radiusBottomLeft)
	{
		float cx;
		float cy;
		float radius;
		if (px < (float)radiusBottomLeft && py < (float)radiusBottomLeft)
		{
			cx = radiusBottomLeft;
			cy = radiusBottomLeft;
			radius = radiusBottomLeft;
		}
		else if (px > (float)(width - radiusBottomRight) && py < (float)radiusBottomRight)
		{
			cx = width - radiusBottomRight;
			cy = radiusBottomRight;
			radius = radiusBottomRight;
		}
		else if (px < (float)radiusTopLeft && py > (float)(height - radiusTopLeft))
		{
			cx = radiusTopLeft;
			cy = height - radiusTopLeft;
			radius = radiusTopLeft;
		}
		else if (px > (float)(width - radiusTopRight) && py > (float)(height - radiusTopRight))
		{
			cx = width - radiusTopRight;
			cy = height - radiusTopRight;
			radius = radiusTopRight;
		}
		else
		{
			return 1f;
		}

		if (radius <= 0f)
			return 1f;

		var dx = px - cx;
		var dy = py - cy;
		var dist = Mathf.Sqrt(dx * dx + dy * dy);
		return Mathf.Clamp01((float)radius - dist + 0.5f);
        }

        private static Sprite BuildFeltBackdrop(int width, int height)
        {
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Expected Obj, but got Unknown
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(width, height, (TextureFormat)4, false);
		((Texture)val).wrapMode = (TextureWrapMode)1;
		((Texture)val).filterMode = (FilterMode)1;
		Color32[] array = new Color32[width * height];
		float num = (float)(width - 1) * 0.5f;
		float num2 = (float)(height - 1) * 0.5f;
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				float num3 = Mathf.PerlinNoise((float)j * 0.05f + 2f, (float)i * 0.06f + 5f);
				float num4 = 1f - Mathf.Clamp01(Vector2.Distance(new Vector2((float)j, (float)i), new Vector2(num, num2)) / ((float)width * 0.85f));
				float num5 = 0.96f + num3 * 0.02f + num4 * 0.015f;
				array[i * width + j] = new Color32((byte)Mathf.Clamp(num5 * 246f, 0f, 255f), (byte)Mathf.Clamp(num5 * 244f, 0f, 255f), (byte)Mathf.Clamp(num5 * 238f, 0f, 255f), byte.MaxValue);
			}
		}
		val.SetPixels32(array);
		val.Apply(false, true);
		MarkRuntimeTexture(val);
		var felt = Sprite.Create(val, new Rect(0f, 0f, (float)width, (float)height), new Vector2(0.5f, 0.5f), 100f);
		MarkRuntimeSprite(felt);
		return felt;
        }

        private static Sprite BuildVignette(int size)
        {
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Expected Obj, but got Unknown
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false);
		((Texture)val).wrapMode = (TextureWrapMode)1;
		((Texture)val).filterMode = (FilterMode)1;
		Color32[] array = new Color32[size * size];
		float num = (float)(size - 1) * 0.5f;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float num2 = Mathf.Clamp01((Vector2.Distance(new Vector2((float)j, (float)i), new Vector2(num, num)) / ((float)size * 0.72f) - 0.35f) / 0.65f);
				num2 = num2 * num2 * 0.72f;
				array[i * size + j] = new Color32((byte)0, (byte)0, (byte)0, (byte)Mathf.RoundToInt(num2 * 255f));
			}
		}
		val.SetPixels32(array);
		val.Apply(false, true);
		MarkRuntimeTexture(val);
		var runtimeSprite = Sprite.Create(val, new Rect(0f, 0f, (float)size, (float)size), new Vector2(0.5f, 0.5f), 100f);
		MarkRuntimeSprite(runtimeSprite);
		return runtimeSprite;
        }

        private static Sprite BuildMenuIcon(string key)
        {
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected Obj, but got Unknown
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(128, 128, (TextureFormat)4, false);
		((Texture)val).wrapMode = (TextureWrapMode)1;
		((Texture)val).filterMode = (FilterMode)1;
		Color32[] array = new Color32[16384];
		float center = 63.5f;
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float x = (float)j + 0.5f;
				float y = (float)i + 0.5f;
				float num = IconCoverage(key, x, y, center);
				array[i * 128 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(Mathf.Clamp01(num) * 255f));
			}
		}
		val.SetPixels32(array);
		val.Apply(false, true);
		MarkRuntimeTexture(val);
		var runtimeSprite = Sprite.Create(val, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f), 100f);
		MarkRuntimeSprite(runtimeSprite);
		return runtimeSprite;
        }

        private static float IconCoverage(string key, float x, float y, float center)
        {
		float num = x - center;
		float num2 = y - center;
            switch (key)
            {
                case "online":
		case "wifi":
			return WifiCoverage(num, num2);
                case "offline":
		case "people":
			return PeopleCoverage(num, num2);
		case "chest":
			return ChestCoverage(num, num2);
		case "trophy":
			return TrophyCoverage(num, num2);
                case "settings":
			return GearCoverage(num, num2);
                case "shop":
			return BagCoverage(num, num2);
                case "custom":
			return PaletteCoverage(num, num2);
		case "arrow":
			return ArrowCoverage(num, num2);
		case "quit":
			return QuitCoverage(num, num2);
                default:
			return RingCoverage(Mathf.Sqrt(num * num + num2 * num2), 22f, 6f);
		}
	}

	private static float WifiCoverage(float dx, float dy)
	{
		float radius = Mathf.Sqrt(dx * dx + dy * dy);
		float num = RingCoverage(radius, 14f, 5f) * SoftStep(dy + 8f);
		float num2 = RingCoverage(radius, 28f, 5f) * SoftStep(dy + 4f);
		float num3 = RingCoverage(radius, 42f, 5f) * SoftStep(dy);
		float num4 = DiscCoverage(dx, dy + 18f, 5.5f);
		float num5 = SoftStep(dy + 22f);
		return Mathf.Max(num4, Mathf.Max(num, Mathf.Max(num2, num3)) * num5);
	}

	private static float PeopleCoverage(float dx, float dy)
	{
		float num = DiscCoverage(dx - 14f, dy - 14f, 11f);
		float num2 = SoftBox(dx - 14f, dy + 14f, 14f, 16f, 8f);
		float num3 = DiscCoverage(dx + 14f, dy - 10f, 10f);
		float num4 = SoftBox(dx + 14f, dy + 16f, 13f, 15f, 7f);
		return Mathf.Max(Mathf.Max(num, num2), Mathf.Max(num3, num4));
	}

	private static float ChestCoverage(float dx, float dy)
	{
		float num = SoftBox(dx, dy + 4f, 28f, 20f, 5f);
		float num2 = SoftBox(dx, dy - 14f, 30f, 10f, 4f);
		float num3 = DiscCoverage(dx, dy + 2f, 6f);
		return Mathf.Max(Mathf.Max(num, num2), num3);
	}

	private static float TrophyCoverage(float dx, float dy)
	{
		float num = SoftBox(dx, dy - 6f, 18f, 16f, 8f);
		float num2 = Mathf.Max(SoftBox(dx - 22f, dy - 8f, 6f, 10f, 3f), SoftBox(dx + 22f, dy - 8f, 6f, 10f, 3f));
		float num3 = SoftBox(dx, dy + 16f, 5f, 10f, 2f);
		float num4 = SoftBox(dx, dy + 28f, 16f, 5f, 2f);
		return Mathf.Max(Mathf.Max(num, num2), Mathf.Max(num3, num4));
	}

	private static float ArrowCoverage(float dx, float dy)
	{
		float num = SoftBox(dx - 4f, dy, 18f, 4f, 2f);
		float num2 = SoftStep(18f - (dx + dy)) * SoftStep(18f - (dx - dy)) * SoftStep(dx + 8f);
		return Mathf.Max(num, num2);
	}

	private static float QuitCoverage(float dx, float dy)
	{
		float num = SoftBox(dx + 6f, dy, 16f, 24f, 4f);
		float num2 = SoftBox(dx + 6f, dy, 8f, 14f, 2f);
		float num3 = SoftBox(dx - 10f, dy, 14f, 3.5f, 1.5f);
		float num4 = SoftStep(10f - (0f - dx + Mathf.Abs(dy) * 1.2f)) * SoftStep(dx + 22f);
		return Mathf.Max(Mathf.Clamp01(num - num2), Mathf.Max(num3, num4));
	}

        private static float GlobeCoverage(float dx, float dy)
        {
		float num = Mathf.Sqrt(dx * dx + dy * dy);
		float num2 = RingCoverage(num, 38f, 5.5f);
		float num3 = SoftBand(Mathf.Abs(dx), 3.2f) * SoftStep(38f - num);
		float num4 = SoftBand(Mathf.Abs(dy), 3.2f) * SoftStep(38f - num);
		return Mathf.Max(num2, Mathf.Max(num3, num4));
        }

        private static float DiceCoverage(float dx, float dy)
        {
		float num = SoftBox(dx, dy, 28f, 28f, 7f);
		float num2 = SoftBox(dx, dy, 16f, 16f, 4f);
		float num3 = Mathf.Clamp01(num - num2);
		float num4 = DiscCoverage(dx, dy, 5.5f);
		return Mathf.Max(num3, num4);
        }

        private static float GearCoverage(float dx, float dy)
        {
		float num = Mathf.Sqrt(dx * dx + dy * dy);
		float num2 = Mathf.Atan2(dy, dx);
		float num3 = 0.5f + 0.5f * Mathf.Cos(num2 * 6f);
		float num4 = SoftStep(34f + num3 * 8f - num) - SoftStep(18f - num);
		float num5 = DiscCoverage(dx, dy, 8f);
		return Mathf.Max(Mathf.Clamp01(num4), num5);
        }

        private static float BagCoverage(float dx, float dy)
        {
		float num = SoftBox(dx, dy + 4f, 26f, 24f, 8f);
		float num2 = RingCoverage(Mathf.Sqrt(dx * dx + (dy - 18f) * (dy - 18f)), 14f, 4.5f) * SoftStep(8f - Mathf.Abs(dx));
		return Mathf.Max(num, num2);
        }

        private static float PaletteCoverage(float dx, float dy)
        {
		float num = DiscCoverage(dx + 12f, dy - 6f, 14f);
		float num2 = DiscCoverage(dx - 10f, dy + 8f, 14f);
		float num3 = DiscCoverage(dx + 2f, dy + 14f, 10f);
		return Mathf.Max(num, Mathf.Max(num2, num3));
        }

        private static float RingCoverage(float radius, float outer, float thickness)
        {
		float num = outer - thickness;
		return SoftStep(outer - radius) - SoftStep(num - radius);
        }

        private static float DiscCoverage(float dx, float dy, float radius)
        {
            return SoftStep(radius - Mathf.Sqrt(dx * dx + dy * dy));
        }

        private static float SoftBox(float dx, float dy, float halfW, float halfH, float radius)
        {
		float num = Mathf.Abs(dx) - (halfW - radius);
		float num2 = Mathf.Abs(dy) - (halfH - radius);
		float num3 = Mathf.Sqrt(Mathf.Max(num, 0f) * Mathf.Max(num, 0f) + Mathf.Max(num2, 0f) * Mathf.Max(num2, 0f));
		float num4 = Mathf.Min(Mathf.Max(num, num2), 0f);
		return SoftStep(radius - (num3 + num4));
        }

        private static float SoftBand(float distance, float halfWidth)
        {
            return SoftStep(halfWidth - Mathf.Abs(distance));
        }

        private static float SoftStep(float edge)
        {
            return Mathf.Clamp01(edge + 0.75f);
        }

        private static Sprite BuildDisc(int size)
        {
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Expected Obj, but got Unknown
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false);
		((Texture)val).wrapMode = (TextureWrapMode)1;
		((Texture)val).filterMode = (FilterMode)1;
		Color32[] array = new Color32[size * size];
		float num = (float)(size - 1) * 0.5f;
		float num2 = (float)size * 0.48f;
		float num3 = (float)size * 0.28f;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float num4 = Vector2.Distance(new Vector2((float)j, (float)i), new Vector2(num, num));
				float num5 = ((num4 <= num2 && num4 >= num3) ? 1f : Mathf.Clamp01(num2 - num4 + 0.6f));
				if (num4 < num3)
				{
					num5 = 1f;
				}
				array[i * size + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(Mathf.Clamp01(num5) * 255f));
			}
		}
		val.SetPixels32(array);
		val.Apply(false, true);
		MarkRuntimeTexture(val);
		var runtimeSprite = Sprite.Create(val, new Rect(0f, 0f, (float)size, (float)size), new Vector2(0.5f, 0.5f), 100f);
		MarkRuntimeSprite(runtimeSprite);
		return runtimeSprite;
        }

        private static Sprite BuildDiamond(int size)
        {
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Expected Obj, but got Unknown
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false);
		((Texture)val).wrapMode = (TextureWrapMode)1;
		((Texture)val).filterMode = (FilterMode)1;
		Color32[] array = new Color32[size * size];
		float num = (float)(size - 1) * 0.5f;
		float num2 = (float)size * 0.46f;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float num3 = Mathf.Abs((float)j - num) + Mathf.Abs((float)i - num);
				float num4 = Mathf.Clamp01(num2 - num3 + 0.7f);
				array[i * size + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(num4 * 255f));
			}
		}
		val.SetPixels32(array);
		val.Apply(false, true);
		MarkRuntimeTexture(val);
		var runtimeSprite = Sprite.Create(val, new Rect(0f, 0f, (float)size, (float)size), new Vector2(0.5f, 0.5f), 100f);
		MarkRuntimeSprite(runtimeSprite);
		return runtimeSprite;
        }

        public static void Place(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
        {
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = new Vector2(12f, 6f);
            rect.offsetMax = new Vector2(-12f, -6f);
		((Transform)rect).localScale = Vector3.one;
	}

	public static void PlaceExact(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		rect.anchorMin = new Vector2(xMin, yMin);
		rect.anchorMax = new Vector2(xMax, yMax);
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		((Transform)rect).localScale = Vector3.one;
        }

        public static void Stretch(RectTransform rect)
        {
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
		((Transform)rect).localScale = Vector3.one;
        }

        public static TextMeshProUGUI CreateAutoLabel(Transform parent, string name, string value, TextAlignmentOptions alignment)
        {
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Expected Obj, but got Unknown
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name, new System.Type[1] { typeof(RectTransform) });
		val.layer = ((Component)parent).gameObject.layer;
		val.transform.SetParent(parent, false);
		TextMeshProUGUI textMeshProUGUI = val.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.text = value;
		textMeshProUGUI.fontStyle = FontStyles.Bold;
		textMeshProUGUI.alignment = alignment;
		textMeshProUGUI.color = LabelColor;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.enableAutoSizing = true;
		textMeshProUGUI.fontSizeMin = 14f;
		textMeshProUGUI.fontSizeMax = 32f;
		textMeshProUGUI.fontSize = 32f;
		textMeshProUGUI.overflowMode = TextOverflowModes.Overflow;
		TMP_FontAsset tMP_FontAsset = ResolveTmpFont();
		if ((UnityEngine.Object)(object)tMP_FontAsset != (UnityEngine.Object)null)
		{
			textMeshProUGUI.font = tMP_FontAsset;
			return textMeshProUGUI;
		}
		((Behaviour)textMeshProUGUI).enabled = false;
		Text text = CreateLabel(val.transform, "Fallback", value, 28, ToAnchor(alignment));
		text.fontStyle = (FontStyle)1;
		text.color = LabelColor;
		text.resizeTextForBestFit = true;
		text.resizeTextMinSize = 14;
		text.resizeTextMaxSize = 32;
		Stretch(text.rectTransform);
		return textMeshProUGUI;
        }

        public static void ApplyAutoText(TextMeshProUGUI label, string value, Color color)
        {
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		if (!((UnityEngine.Object)(object)label == (UnityEngine.Object)null))
		{
            label.text = value;
            label.color = color;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 32f;
			Text componentInChildren = ((Component)label).GetComponentInChildren<Text>(true);
			if (!((UnityEngine.Object)(object)componentInChildren == (UnityEngine.Object)null))
			{
				componentInChildren.text = value;
				componentInChildren.color = color;
				componentInChildren.resizeTextForBestFit = true;
				componentInChildren.resizeTextMinSize = 14;
				componentInChildren.resizeTextMaxSize = 32;
			}
		}
        }

        private static TMP_FontAsset ResolveTmpFont()
        {
		TMP_FontAsset primary = UIThemeConfig.PrimaryFont;
		if ((UnityEngine.Object)(object)primary != (UnityEngine.Object)null)
		{
			return primary;
		}
		if (Resources.Load("TMP Settings") == (UnityEngine.Object)null)
		{
                return null;
		}
            return TMP_Settings.defaultFontAsset;
        }

        private static TextAnchor ToAnchor(TextAlignmentOptions alignment)
        {
            switch (alignment)
            {
		case TextAlignmentOptions.TopLeft:
                case TextAlignmentOptions.Left:
                case TextAlignmentOptions.BottomLeft:
		case TextAlignmentOptions.MidlineLeft:
			return (TextAnchor)3;
		case TextAlignmentOptions.TopRight:
                case TextAlignmentOptions.Right:
                case TextAlignmentOptions.BottomRight:
		case TextAlignmentOptions.MidlineRight:
			return (TextAnchor)5;
                default:
			return (TextAnchor)4;
		}
	}

	static UiFactory()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
	}
    }
}
