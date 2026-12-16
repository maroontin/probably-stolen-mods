using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// a "Mod Settings" window for the options window sections of every mod that joins, reached below Options in the pause menu and the main menu
// a mod owning no options row gets its Mods menu settings window there instead, as the game builds it, joined or not
// each mod compiles its own copy, every joined copy patches, only the highest version acts
// the options stay in GameOptionRegistry and both windows build all of them, each shows a part
// so Apply, greying rules and the key conflict check behave as in one window
// ActiveWhen greys a joined mod's Mods menu settings while their rules are false, done by that mod's own copy wherever the window shows
internal static class ModSettingsMenu
{
	// the contract between copies, it never changes:
	// a root object of this name, one child "<version> <mod id>" per joined mod, the highest version acts, the first child on a tie
	// version 0 joined but cannot act, its mod's sections still move with a copy that can
	// whatever a later version adds goes below its own child, never as another child of the root
	// a hosted settings window keeps its own controls, moved and never rebuilt, as each mod's own ActiveWhen greys them wherever they sit
	// every released change to this file raises VERSION, two copies of one version must behave the same
	const string ROOT_NAME = "OwnlyMe.ModSettingsMenu";
	const int VERSION = 2;

	const string BUTTON_NAME = "ButtonModSettings";
	const string LIST_ID_PREFIX = "modsettings_list:";
	const float LIST_WIDTH = 299f;
	const float PANE_GAP = 7f;
	// half the scroll view's 5
	const float ROW_SPACING = 2.5f;
	// the panes reach past the window's content (40 in on the left, 90 on the right for the frame's notch), evening their margins to the frame
	const int PANES_OUT_LEFT = 15;
	const int PANES_OUT_RIGHT = 25;
	// labels wrap at the vanilla 988, wider loses which label belongs to which control
	// the options pane keeps its width, the list's is added on top
	const float PANEL_WIDTH = LIST_WIDTH + 785f;
	// vanilla 306 both, a dropdown also spans a slider's number and the row's spacing of 4, so both start at one edge
	const float SLIDER_WIDTH = 190f;
	const float READOUT_WIDTH = 56f;
	const float DROPDOWN_WIDTH = SLIDER_WIDTH + READOUT_WIDTH + 4f;
	// the game's button text colours (ButtonTextColor), normal and hover
	static readonly Color listTextColor = new Color32(138, 191, 187, 255);
	static readonly Color selectedTextColor = new Color32(224, 208, 155, 255);
	internal static readonly Color rowHoverColor = new Color(1f, 1f, 1f, 0.05f);
	// the mod list's rows keep a faint backdrop at rest and darken while pressed, the options rows do neither
	internal static readonly Color listRowColor = new Color(1f, 1f, 1f, 0.09f);
	internal static readonly Color listRowHoverColor = new Color(1f, 1f, 1f, 0.2f);
	internal static readonly Color listRowPressColor = new Color(1f, 1f, 1f, 0.05f);
	// past both row ends, the scroll views keep 14 inside their mask on the left and 6 on the right
	const float ROW_HOVER_REACH = 4f;
	// a dropdown's height, so slider rows (24) light up as tall as checkbox and dropdown rows
	const float ROW_MIN_HEIGHT = 32f;
	// the game's 30 dwarfs the 20 of the option labels
	const float HEADER_FONT_SIZE = 24f;
	// the game's fade for a locked button, also a greyed row's
	internal const float FADED_ALPHA = 0.45f;
	// the Mods panel's picture, the same frame drawn wider, only reachable in the main menu
	// a static reference keeps it loaded in game
	static Sprite wideArt;

	// by locale code, any other falls back to en
	static readonly Dictionary<string, string> titles = new Dictionary<string, string>
	{
		["en"] = "Mod Settings",
		["de"] = "Mod-Einstellungen",
	};

	static string modId;
	static Harmony harmony;
	// this copy's child under the root
	static GameObject announcement;

	// per window build: whether this copy acts, whether it builds the mod settings window, which mods joined
	static bool acting;
	static bool opening;
	static bool missingButtonReported;
	static readonly HashSet<string> joinedMods = new HashSet<string>();
	// each the objects its BuildSection added
	static readonly List<(string owner, List<GameObject> parts)> movedSections = new List<(string, List<GameObject>)>();
	static readonly List<string> listedMods = new List<string>();
	static RectTransform sectionContainer;
	// kept across opens
	static string selectedMod;

	// listed mods shown through their Mods menu settings window
	static readonly List<string> hostedMods = new List<string>();
	// the shown one's settings window, hidden once emptied, and what left it
	static CustomUIWindow hostShell;
	static readonly List<GameObject> hostedParts = new List<GameObject>();
	// hidden while a hosted page shows its own Reset and Apply
	static GameObject applyRow;
	// "<mod id>:<key>" of csv formats already reported unusable, once a session as ModHelper does
	static readonly HashSet<string> warnedFormats = new HashSet<string>();
	// a fade that threw once stays off, it would throw on every change
	static bool fadeFailed;

	// this copy's mod's settings by key, each usable while its rule holds
	internal static readonly Dictionary<string, Func<ModSettingsPending, bool>> activeRules = new Dictionary<string, Func<ModSettingsPending, bool>>();

	// from Init
	internal static void Join(ModManifest manifest)
	{
		if (announcement != null)
			return;
		modId = manifest.ID;
		harmony = new Harmony("mod." + modId + ".modsettingsmenu");
		int announcedVersion = VERSION;
		try
		{
			harmony.Patch(AccessTools.Method(typeof(GameOptionUIManager), "OpenUI"),
				prefix: new HarmonyMethod(typeof(ModSettingsMenu), nameof(BeforeOpen)),
				postfix: new HarmonyMethod(typeof(ModSettingsMenu), nameof(AfterOpen)));
			harmony.Patch(AccessTools.Method(typeof(GameOptionUIManager), "BuildSection"),
				prefix: new HarmonyMethod(typeof(ModSettingsMenu), nameof(BeforeSection)),
				postfix: new HarmonyMethod(typeof(ModSettingsMenu), nameof(AfterSection)));
			harmony.Patch(AccessTools.Method(typeof(EscapeUIManager), "OpenEscapeMenu"),
				postfix: new HarmonyMethod(typeof(ModSettingsMenu), nameof(AfterPauseMenu)));
			harmony.Patch(AccessTools.Method(typeof(MainMenuUIController), "Start"),
				postfix: new HarmonyMethod(typeof(ModSettingsMenu), nameof(AfterMainMenu)));
			harmony.Patch(AccessTools.Method(typeof(GameOptionUIManager), "RefreshRules"),
				postfix: new HarmonyMethod(typeof(ModSettingsMenu), nameof(AfterRules)));
		}
		catch (Exception exception)
		{
			// joined as version 0: a copy that can act still moves this mod's sections, without one they stay in the options window
			// still usable either way, so a warning, a game update breaking every copy would otherwise raise an error per mod
			Debug.LogWarning("[" + modId + "] mod settings menu joins without acting, a patch failed: " + exception);
			harmony.UnpatchAll(harmony.Id);
			announcedVersion = 0;
		}

		GameObject root = GameObject.Find(ROOT_NAME);
		if (root == null)
		{
			root = new GameObject(ROOT_NAME);
			Object.DontDestroyOnLoad(root);
		}
		announcement = new GameObject(announcedVersion + " " + modId);
		announcement.transform.SetParent(root.transform, false);
		// rules declared before Join
		if (activeRules.Count > 0)
			announcement.AddComponent<ModSettingsGreying>().modId = modId;
	}

	// from OnDisable, the next copy in line takes over
	internal static void Leave()
	{
		if (announcement != null)
			Object.Destroy(announcement);
		announcement = null;
		harmony?.UnpatchAll(harmony.Id);
	}

	// from Init, for a setting of this mod's ModConfig: faded and locked while the rule is false
	// the rule reads the settings window's controls before Apply, as an options row's interactable does
	internal static void ActiveWhen(string key, Func<ModSettingsPending, bool> rule)
	{
		activeRules[key] = rule;
		if (announcement != null && announcement.GetComponent<ModSettingsGreying>() == null)
			announcement.AddComponent<ModSettingsGreying>().modId = modId;
	}

	static bool IsWinner()
	{
		if (announcement == null || announcement.transform.parent == null)
			return false;
		Transform winner = null;
		int winnerVersion = int.MinValue;
		foreach (Transform child in announcement.transform.parent)
		{
			int space = child.name.IndexOf(' ');
			if (space > 0 && int.TryParse(child.name.Substring(0, space), out int version) && version > winnerVersion)
			{
				winner = child;
				winnerVersion = version;
			}
		}
		return winner == announcement.transform;
	}

	internal static string Title()
	{
		return titles.TryGetValue(LocHelper.GetCurrentLocaleCode() ?? "", out string title) ? title : titles["en"];
	}

	// the options window's own manager, so Esc, key capture and Apply stay the game's
	internal static void Open()
	{
		GameOptionUIManager options = StoreUIManager.Instance != null ? StoreUIManager.Instance.gameOptionUIManager : GameOptionUIManager.Instance;
		if (options == null)
		{
			Debug.LogError("[" + modId + "] mod settings menu found no options window to open");
			return;
		}
		opening = true;
		try
		{
			options.OpenUI();
		}
		finally
		{
			opening = false;
		}
	}

	static void BeforeOpen()
	{
		acting = IsWinner();
		if (!acting)
			return;
		// the pause menu may not have opened yet this session
		if (!opening)
			EnsureMenuButton();
		movedSections.Clear();
		sectionContainer = null;
		joinedMods.Clear();
		foreach (Transform child in announcement.transform.parent)
		{
			int space = child.name.IndexOf(' ');
			if (space > 0)
				joinedMods.Add(child.name.Substring(space + 1));
		}
	}

	static void BeforeSection(CustomUIBuilder builder, out int __state)
	{
		__state = -1;
		if (!acting)
			return;
		sectionContainer = builder.CurrentContainer;
		__state = sectionContainer.childCount;
	}

	// a throw here would end the options window's build
	static void AfterSection(CustomUIBuilder builder, GameOptionRegistry.Section section, int __state)
	{
		if (__state < 0)
			return;
		try
		{
			string owner = OwnerOf(section);
			bool moved = owner != null && joinedMods.Contains(owner);

			List<GameObject> parts = new List<GameObject>();
			for (int i = __state; i < sectionContainer.childCount; i++)
				parts.Add(sectionContainer.GetChild(i).gameObject);
			// a moved section shows only in the mod settings window, once its mod is selected
			// the options window never shows it, without a menu button the Mods menu's settings window still holds its options
			foreach (GameObject part in parts)
				part.SetActive(!opening && !moved);
			if (opening && moved && parts.Count > 0)
				movedSections.Add((owner, parts));
		}
		catch (Exception exception)
		{
			Debug.LogError("[" + modId + "] mod settings menu could not sort section " + section?.id + ": " + exception);
		}
	}

	// ModHelper names a mod's own sections "<mod id>:<section>", but keeps a vanilla id as it is
	// a mod registering there first becomes the source of a vanilla section, which never moves
	static string OwnerOf(GameOptionRegistry.Section section)
	{
		if (GameOptionRegistry.IsVanillaSection(section.id))
			return null;
		if (section.source != null)
			return section.source;
		int colon = section.id.IndexOf(':');
		return colon > 0 ? section.id.Substring(0, colon) : null;
	}

	// splits the built window into the mod list and the options beside it
	static void AfterOpen()
	{
		if (!acting || !opening)
			return;
		bool laidOut = false;
		try
		{
			CustomUIWindow window = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(GameOptionUIManager.WINDOW_ID) : null;
			if (window == null || !window.IsAlive || sectionContainer == null)
				return;
			window.SetTitle(Title());
			// a hosted page's settings window goes with this one
			Action closing = window.onClose;
			window.onClose = () =>
			{
				CloseHost();
				closing?.Invoke();
			};
			CustomUIElement apply = window.Get("apply");
			applyRow = apply?.root != null ? apply.root.transform.parent.gameObject : null;

			Dictionary<string, string> modNames = new Dictionary<string, string>();
			List<LoadedMod> mods = ModLoader.Mods;
			foreach (LoadedMod mod in mods)
				modNames[mod.Manifest.ID] = mod.Manifest.Name;
			listedMods.Clear();
			foreach (var (owner, _) in movedSections)
			{
				if (!listedMods.Contains(owner))
					listedMods.Add(owner);
			}
			// a mod owning any options row, vanilla sections included, keeps only those rows
			// Apply here writes every row back from its widget, so a hosted page beside them would undo changes made in either
			HashSet<string> rowOwners = new HashSet<string>();
			foreach (GameOptionRegistry.Section section in GameOptionRegistry.Sections)
			{
				foreach (GameOptionRegistry.Entry entry in section.entries)
				{
					int colon = entry.id != null ? entry.id.IndexOf(':') : -1;
					string rowOwner = entry.source ?? (colon > 0 ? entry.id.Substring(0, colon) : null);
					if (rowOwner != null)
						rowOwners.Add(rowOwner);
				}
			}
			hostedMods.Clear();
			foreach (LoadedMod mod in mods)
			{
				string hostedId = mod.Manifest.ID;
				if (mod.IsEnabled && ModConfig.HasSettings(hostedId) && !rowOwners.Contains(hostedId) && !listedMods.Contains(hostedId))
					hostedMods.Add(hostedId);
			}
			listedMods.AddRange(hostedMods);
			listedMods.Sort((a, b) => string.Compare(modNames.TryGetValue(a, out string nameA) ? nameA : a, modNames.TryGetValue(b, out string nameB) ? nameB : b, StringComparison.OrdinalIgnoreCase));

			// the scroll view holding the sections, a direct child of the window's content
			RectTransform content = window.ContentRoot;
			Transform optionsPane = sectionContainer;
			while (optionsPane.parent != null && optionsPane.parent != content)
				optionsPane = optionsPane.parent;
			if (optionsPane.parent != content)
			{
				Debug.LogError("[" + modId + "] mod settings menu found the options window laid out differently, mod list left out");
				return;
			}

			CustomUIBuilder builder = new CustomUIBuilder(CustomUIManager.Instance, window, content);
			builder.BeginRow(PANE_GAP, TextAnchor.UpperLeft);
			RectTransform split = builder.CurrentContainer;
			split.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(-PANES_OUT_LEFT, -PANES_OUT_RIGHT, 0, 0);
			split.SetSiblingIndex(optionsPane.GetSiblingIndex());
			LayoutElement splitLayout = split.gameObject.AddComponent<LayoutElement>();
			splitLayout.flexibleWidth = 1f;
			splitLayout.flexibleHeight = 1f;

			// mod list
			builder.BeginScrollFlexible();
			VerticalLayoutGroup listColumn = builder.CurrentContainer.GetComponent<VerticalLayoutGroup>();
			if (listColumn != null)
				listColumn.spacing = ROW_SPACING;
			VerticalLayoutGroup optionsColumn = sectionContainer.GetComponent<VerticalLayoutGroup>();
			if (optionsColumn != null)
				optionsColumn.spacing = ROW_SPACING;
			LayoutElement listLayout = split.GetChild(0).GetComponent<LayoutElement>();
			listLayout.minWidth = LIST_WIDTH;
			listLayout.preferredWidth = LIST_WIDTH;
			listLayout.flexibleWidth = 0f;
			foreach (string listed in listedMods)
			{
				string listedId = listed;
				builder.BeginRow(0f, TextAnchor.MiddleLeft);
				GameObject nameRow = builder.CurrentContainer.gameObject;
				string shownName = modNames.TryGetValue(listedId, out string name) ? name : listedId;
				builder.AddLabel(shownName, LIST_ID_PREFIX + listedId);
				builder.End();
				// clicks land on the row's backdrop
				if (builder.Last.text != null)
					builder.Last.text.raycastTarget = false;
				// the default fonts lack other scripts, the Mods menu swaps the font for names the same way
				if (builder.Last.text != null && ScriptFontSwap.FontForText(shownName) != null)
					ScriptFontSwap.Apply(builder.Last.text, shownName);
				AddRowHover<ModSettingsListRowHover>(nameRow).SetColors(ModSettingsMenu.listRowColor, ModSettingsMenu.listRowHoverColor);
				nameRow.GetComponent<LayoutElement>().flexibleWidth = 1f;
				Button click = nameRow.AddComponent<Button>();
				click.transition = Selectable.Transition.None;
				click.onClick.AddListener(() => SwitchTo(listedId));
			}
			builder.End();
			builder.End();
			optionsPane.SetParent(split, false);
			// the visible box is the panel around the content, the window's root is a full screen dim backdrop
			RectTransform panel = content.parent as RectTransform;
			Image panelImage = panel != null ? panel.GetComponent<Image>() : null;
			if (panelImage != null && wideArt != null)
				panelImage.sprite = wideArt;
			if (panel != null)
				panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, PANEL_WIDTH);
			Decorate(window, GameOptionRegistry.Sections);

			// the game's scroll views hide their scrollbar when everything fits, a short mod list keeps its track as the pane's edge
			ScrollRect listScroll = split.GetChild(0).GetComponentInChildren<ScrollRect>();
			Scrollbar listBar = listScroll != null ? listScroll.verticalScrollbar : null;
			if (listBar != null && listBar.handleRect != null)
			{
				listScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
				listBar.gameObject.SetActive(true);
				ModSettingsScrollTrack track = listBar.gameObject.AddComponent<ModSettingsScrollTrack>();
				track.bar = listBar;
				track.handle = listBar.handleRect.GetComponent<Image>();
			}

			// key capture reports in the keybind section's header, which stays hidden here
			CustomUIElement keyNote = window.Get("note_" + GameOptionRegistry.SECTION_KEYBIND);
			if (keyNote != null && keyNote.root != null)
			{
				keyNote.root.transform.SetParent(content, false);
				keyNote.root.transform.SetSiblingIndex(split.GetSiblingIndex() + 1);
			}

			if (listedMods.Count > 0)
				Select(window, listedMods.Contains(selectedMod) ? selectedMod : listedMods[0]);
			laidOut = true;
		}
		catch (Exception exception)
		{
			Debug.LogError("[" + modId + "] mod settings menu could not lay out its window: " + exception);
		}
		finally
		{
			// without the list every moved section shows, one long page instead of none
			if (!laidOut)
			{
				foreach (var (_, parts) in movedSections)
				{
					foreach (GameObject part in parts)
					{
						if (part != null)
							part.SetActive(true);
					}
				}
			}
		}
	}

	// smaller headers, narrower sliders and dropdowns, a backdrop lighting the hovered row
	static void Decorate(CustomUIWindow window, List<GameOptionRegistry.Section> sections)
	{
		foreach (GameOptionRegistry.Section section in sections)
		{
			// BuildSection skips an empty section, header included
			if (section.entries.Count == 0)
				continue;
			CustomUIElement header = window.Get("section_" + section.id);
			if (header?.text != null)
				header.text.fontSize = HEADER_FONT_SIZE;
			foreach (GameOptionRegistry.Entry entry in section.entries)
			{
				CustomUIElement control = window.Get(entry.id);
				if (control?.root == null)
					continue;
				if (entry.kind == GameOptionRegistry.Kind.Slider)
					control.SetFixedWidth(SLIDER_WIDTH);
				else if (entry.kind == GameOptionRegistry.Kind.Dropdown)
					control.SetFixedWidth(DROPDOWN_WIDTH);
				GameObject row = control.root.transform.parent.gameObject;
				if (row.GetComponent<ModSettingsRowHover>() == null)
					AddRowHover<ModSettingsRowHover>(row);
			}
		}
	}

	// a greyed options row fades as an ActiveWhen one does, the game locks a checkbox or slider without a change in look
	// after every rule check: when the window opens, after each change and after a page rebuild
	static void AfterRules()
	{
		// filled only while the mod settings window shows, so the options window keeps the game's look
		if (!acting || movedSections.Count == 0 || fadeFailed)
			return;
		try
		{
			CustomUIWindow window = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(GameOptionUIManager.WINDOW_ID) : null;
			if (window == null || !window.IsAlive)
				return;
			HashSet<GameObject> movedRows = new HashSet<GameObject>();
			foreach (var (_, parts) in movedSections)
				movedRows.UnionWith(parts);
			foreach (GameOptionRegistry.Section section in GameOptionRegistry.Sections)
			{
				foreach (GameOptionRegistry.Entry entry in section.entries)
				{
					if (entry.interactable == null)
						continue;
					CustomUIElement control = window.Get(entry.id);
					// a button the game faded itself
					if (control?.root == null || control.root.GetComponent<CanvasGroup>() != null)
						continue;
					Transform row = control.root.transform.parent;
					if (row == null || !movedRows.Contains(row.gameObject))
						continue;
					// as the game's rule check just left it
					bool usable = control.toggle != null ? control.toggle.interactable
						: control.slider != null ? control.slider.interactable
						: control.dropdown != null ? control.dropdown.interactable
						: control.button != null ? control.button.interactable
						: control.input == null || control.input.interactable;
					CanvasGroup fade = row.GetComponent<CanvasGroup>();
					if (fade == null && usable)
						continue;
					if (fade == null)
						fade = row.gameObject.AddComponent<CanvasGroup>();
					fade.alpha = usable ? 1f : FADED_ALPHA;
				}
			}
		}
		catch (Exception exception)
		{
			fadeFailed = true;
			Debug.LogError("[" + modId + "] mod settings menu stops fading greyed options: " + exception);
		}
	}

	// behind the row, outside its layout and reaching past its ends
	// its Image takes the row's raycasts, so the gaps between label and control hover and click too
	static T AddRowHover<T>(GameObject row) where T : ModSettingsRowHover
	{
		GameObject backdrop = new GameObject("hover", typeof(RectTransform));
		RectTransform backdropRect = (RectTransform)backdrop.transform;
		backdropRect.SetParent(row.transform, false);
		backdropRect.SetAsFirstSibling();
		backdropRect.anchorMin = Vector2.zero;
		backdropRect.anchorMax = Vector2.one;
		backdropRect.offsetMin = new Vector2(-ROW_HOVER_REACH, 0f);
		backdropRect.offsetMax = new Vector2(ROW_HOVER_REACH, 0f);
		backdrop.AddComponent<LayoutElement>().ignoreLayout = true;
		Image backdropImage = backdrop.AddComponent<Image>();
		backdropImage.color = Color.clear;
		T hover = row.AddComponent<T>();
		hover.backdrop = backdropImage;
		LayoutElement rowLayout = row.GetComponent<LayoutElement>();
		if (rowLayout == null)
			rowLayout = row.AddComponent<LayoutElement>();
		rowLayout.minHeight = ROW_MIN_HEIGHT;
		return hover;
	}

	// the page being left is rebuilt from the stored values, dropping what was not applied as closing does
	// only that page can hold unapplied changes, and a whole window rebuild lags noticeably
	static void SwitchTo(string modToShow)
	{
		if (modToShow == selectedMod)
			return;
		string leaving = selectedMod;
		CustomUIWindow window = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(GameOptionUIManager.WINDOW_ID) : null;
		GameOptionUIManager options = StoreUIManager.Instance != null ? StoreUIManager.Instance.gameOptionUIManager : GameOptionUIManager.Instance;
		MethodInfo buildSection = AccessTools.Method(typeof(GameOptionUIManager), "BuildSection");
		MethodInfo refreshRules = AccessTools.Method(typeof(GameOptionUIManager), "RefreshRules");
		FieldInfo elementsField = AccessTools.Field(typeof(CustomUIWindow), "elements");
		// a running key capture or a missing piece rebuilds the whole window
		if (window == null || !window.IsAlive || options == null || sectionContainer == null || buildSection == null || refreshRules == null || elementsField == null || KeyBindHelper.IsCapturing)
		{
			selectedMod = modToShow;
			Open();
			return;
		}
		try
		{
			List<GameObject> oldParts = new List<GameObject>();
			foreach (var (owner, parts) in movedSections)
			{
				if (owner == leaving)
					oldParts.AddRange(parts);
			}
			movedSections.RemoveAll(moved => moved.owner == leaving);

			// the window keeps its elements by id and warns when a rebuilt one replaces an old one
			Dictionary<string, CustomUIElement> elements = (Dictionary<string, CustomUIElement>)elementsField.GetValue(window);
			List<string> staleIds = new List<string>();
			foreach (KeyValuePair<string, CustomUIElement> element in elements)
			{
				if (element.Value == null || element.Value.root == null)
				{
					staleIds.Add(element.Key);
					continue;
				}
				foreach (GameObject part in oldParts)
				{
					if (part != null && element.Value.root.transform.IsChildOf(part.transform))
					{
						staleIds.Add(element.Key);
						break;
					}
				}
			}
			foreach (string staleId in staleIds)
				elements.Remove(staleId);
			foreach (GameObject part in oldParts)
			{
				if (part != null)
				{
					part.SetActive(false);
					Object.Destroy(part);
				}
			}

			// AfterSection files the new parts as hidden moved sections, as in a window build
			List<GameOptionRegistry.Section> rebuilt = GameOptionRegistry.Sections.FindAll(section => OwnerOf(section) == leaving);
			CustomUIBuilder builder = new CustomUIBuilder(CustomUIManager.Instance, window, sectionContainer);
			opening = true;
			try
			{
				foreach (GameOptionRegistry.Section section in rebuilt)
					buildSection.Invoke(options, new object[] { builder, section });
			}
			finally
			{
				opening = false;
			}
			Decorate(window, rebuilt);
			refreshRules.Invoke(options, null);
		}
		catch (Exception exception)
		{
			Debug.LogError("[" + modId + "] mod settings menu could not rebuild the page it left, rebuilding the window: " + exception);
			selectedMod = modToShow;
			Open();
			return;
		}
		Select(window, modToShow);
	}

	static void Select(CustomUIWindow window, string selected)
	{
		if (window == null || !window.IsAlive)
			return;
		selectedMod = selected;
		CloseHost();
		foreach ((string owner, List<GameObject> parts) in movedSections)
		{
			foreach (GameObject part in parts)
			{
				if (part != null)
					part.SetActive(owner == selected);
			}
		}
		if (hostedMods.Contains(selected))
			Host(selected);

		// text in other scripts gets the game's font for it, which the game does for mod names alone
		List<GameObject> shown = new List<GameObject>(hostedParts);
		foreach ((string owner, List<GameObject> parts) in movedSections)
		{
			if (owner == selected)
				shown.AddRange(parts);
		}
		foreach (GameObject part in shown)
		{
			if (part == null)
				continue;
			foreach (TextMeshProUGUI text in part.GetComponentsInChildren<TextMeshProUGUI>(true))
			{
				if (ScriptFontSwap.FontForText(text.text) != null)
					ScriptFontSwap.Apply(text, text.text);
			}
			// a dropdown's caption and list items take the font its choices need
			foreach (TMP_Dropdown dropdown in part.GetComponentsInChildren<TMP_Dropdown>(true))
			{
				TMP_FontAsset choicesFont = ScriptFontSwap.FontForText(string.Join("\n", dropdown.options.ConvertAll(option => option.text)));
				if (choicesFont == null)
					continue;
				if (dropdown.captionText != null)
					dropdown.captionText.font = choicesFont;
				if (dropdown.itemText != null)
					dropdown.itemText.font = choicesFont;
			}
		}
		foreach (string listed in listedMods)
		{
			CustomUIElement listName = window.Get(LIST_ID_PREFIX + listed);
			if (listName?.text != null)
				listName.text.color = listed == selected ? selectedTextColor : listTextColor;
		}
		ScrollRect scroll = sectionContainer != null ? sectionContainer.GetComponentInParent<ScrollRect>() : null;
		if (scroll != null)
			scroll.verticalNormalizedPosition = 1f;
	}

	// the mod's own Mods menu settings window, its rows moved into the options pane, its Reset and Apply in place of the window's Apply
	// the emptied window stays alive but hidden: its buttons find their widgets by id wherever they sit, and Esc passes over a hidden window
	static void Host(string hosted)
	{
		try
		{
			LoadedMod mod = ModLoader.Mods.Find(loaded => loaded.Manifest.ID == hosted);
			CustomUIWindow shell = mod != null ? ModConfigWindow.Open(mod) : null;
			if (shell == null || !shell.IsAlive)
			{
				Debug.LogError("[" + modId + "] mod settings menu could not open the settings of " + hosted);
				return;
			}
			hostShell = shell;
			shell.closeOnEscape = false;
			// closed from elsewhere, when every window closes or the Mods menu opens the same one
			Action closing = shell.onClose;
			shell.onClose = () =>
			{
				closing?.Invoke();
				if (hostShell == shell)
					CloseHost();
			};

			// its content: the rows' scroll view, then a separator, the Reset and Apply row and the restart note
			// found above a shown control: a dropdown's list template holds a scroll view too, and a mod may hide a control outside any row
			ModConfig config = ModConfig.Find(hosted);
			ScrollRect shellScroll = null;
			if (config != null)
			{
				foreach (ConfigEntry entry in config.Entries)
				{
					CustomUIElement control = shell.Get(entry.Key);
					if (control?.root != null && control.root.activeInHierarchy)
						shellScroll = control.root.GetComponentInParent<ScrollRect>();
					if (shellScroll != null)
						break;
				}
			}
			RectTransform shellContent = shell.ContentRoot;
			Transform scrollView = shellScroll != null ? shellScroll.transform : null;
			while (scrollView != null && scrollView.parent != shellContent)
				scrollView = scrollView.parent;
			if (scrollView == null || shellScroll.content == null)
			{
				Debug.LogError("[" + modId + "] mod settings menu found the settings window of " + hosted + " laid out differently");
				CloseHost();
				return;
			}
			List<Transform> rows = new List<Transform>();
			foreach (Transform row in shellScroll.content)
				rows.Add(row);
			// the window's own separator already sits above its Apply row
			List<Transform> bottom = new List<Transform>();
			for (int i = scrollView.GetSiblingIndex() + 1; i < shellContent.childCount; i++)
			{
				Transform part = shellContent.GetChild(i);
				if (part.name != "separator_pad")
					bottom.Add(part);
			}
			foreach (Transform row in rows)
			{
				row.SetParent(sectionContainer, false);
				hostedParts.Add(row.gameObject);
			}
			// without an Apply row to stand in for, the buttons follow the rows
			Transform bottomParent = applyRow != null ? applyRow.transform.parent : sectionContainer;
			int slot = applyRow != null ? applyRow.transform.GetSiblingIndex() + 1 : sectionContainer.childCount;
			foreach (Transform part in bottom)
			{
				part.SetParent(bottomParent, false);
				part.SetSiblingIndex(slot++);
				hostedParts.Add(part.gameObject);
			}
			if (applyRow != null)
				applyRow.SetActive(false);
			shell.Hide();
			DecorateHosted(shell, config, mod);
		}
		catch (Exception exception)
		{
			Debug.LogError("[" + modId + "] mod settings menu could not show the settings of " + hosted + ": " + exception);
			// a throw inside Open leaves its window shown and not yet ours
			if (hostShell == null && CustomUIManager.Instance != null)
				CustomUIManager.Instance.GetWindow(ModConfigWindow.WINDOW_ID_PREFIX + hosted)?.Close();
			CloseHost();
		}
	}

	// as Decorate does for option rows, plus a number before each slider as the options window shows one
	// the settings window shows section and choice names as Define wrote them, so the hosted mod's csv may name them:
	// modsettings_section_<section>, modsettings_choice_<key>_<choice>, and modsettings_format_<key> for a slider's number
	// mods ship these keys, later versions keep reading them
	static void DecorateHosted(CustomUIWindow shell, ModConfig config, LoadedMod mod)
	{
		// the game's language, else English, else none - ModHelper.GetLocalized without its warning for a missing key
		string Localized(string key)
		{
			string locale = LocHelper.GetCurrentLocaleCode();
			if (mod.Localization.TryGetValue(string.IsNullOrEmpty(locale) ? "en" : locale, out Dictionary<string, string> strings) && strings.TryGetValue(key, out string text))
				return text;
			return mod.Localization.TryGetValue("en", out strings) && strings.TryGetValue(key, out text) ? text : null;
		}

		foreach (string section in config.Sections)
		{
			CustomUIElement header = shell.Get("section_" + section);
			if (header?.text == null)
				continue;
			header.text.fontSize = HEADER_FONT_SIZE;
			string sectionName = Localized("modsettings_section_" + section);
			if (sectionName != null)
				header.SetText(sectionName);
		}
		foreach (ConfigEntry entry in config.Entries)
		{
			CustomUIElement control = shell.Get(entry.Key);
			// only a control in a row of its own, RatLens keeps its palette's text box hidden between the rows
			Transform rowTransform = control?.root != null ? control.root.transform.parent : null;
			if (rowTransform == null || rowTransform.parent != sectionContainer)
				continue;
			GameObject row = rowTransform.gameObject;
			if (control.slider != null)
			{
				control.SetFixedWidth(SLIDER_WIDTH);
				CustomUIBuilder rowBuilder = new CustomUIBuilder(CustomUIManager.Instance, shell, (RectTransform)rowTransform);
				rowBuilder.AddLabel("");
				CustomUIElement readout = rowBuilder.Last;
				if (readout?.root != null && readout.text != null)
				{
					readout.SetFixedWidth(READOUT_WIDTH);
					readout.text.alignment = TextAlignmentOptions.Right;
					readout.text.enableWordWrapping = false;
					readout.text.overflowMode = TextOverflowModes.Overflow;
					readout.root.transform.SetSiblingIndex(control.root.transform.GetSiblingIndex());
					ModSettingsSliderReadout follow = readout.root.AddComponent<ModSettingsSliderReadout>();
					follow.slider = control.slider;
					follow.text = readout.text;
					// tried once here, so a broken one costs a warning and not an exception per frame
					string format = Localized("modsettings_format_" + entry.Key);
					if (format != null)
					{
						try
						{
							string.Format(CultureInfo.InvariantCulture, format, control.slider.wholeNumbers ? (object)0 : 0f);
							follow.format = format;
						}
						catch (FormatException)
						{
							if (warnedFormats.Add(mod.Manifest.ID + ":" + entry.Key))
								Debug.LogWarning("[" + modId + "] mod settings menu shows a plain number for " + mod.Manifest.ID + "'s " + entry.Key + ", its modsettings_format_" + entry.Key + " is no format for that value");
						}
					}
				}
			}
			else if (control.dropdown != null || control.input != null)
				control.SetFixedWidth(DROPDOWN_WIDTH);
			// the settings window reads and writes a dropdown by position, so a renamed choice stores as before
			if (control.dropdown != null && entry.Choices != null)
			{
				bool renamed = false;
				for (int i = 0; i < entry.Choices.Length && i < control.dropdown.options.Count; i++)
				{
					string choiceName = Localized("modsettings_choice_" + entry.Key + "_" + entry.Choices[i]);
					if (choiceName == null)
						continue;
					control.dropdown.options[i].text = choiceName;
					renamed = true;
				}
				if (renamed)
					control.dropdown.RefreshShownValue();
			}
			if (row.GetComponent<ModSettingsRowHover>() == null)
				AddRowHover<ModSettingsRowHover>(row);
		}
	}

	// drops what the hosted page did not apply, as leaving an option page does
	static void CloseHost()
	{
		CustomUIWindow shell = hostShell;
		hostShell = null;
		foreach (GameObject part in hostedParts)
		{
			if (part != null)
			{
				part.SetActive(false);
				Object.Destroy(part);
			}
		}
		hostedParts.Clear();
		if (applyRow != null)
			applyRow.SetActive(true);
		if (shell != null && shell.IsAlive)
			shell.Close();
	}

	static void AfterPauseMenu()
	{
		if (IsWinner())
			EnsureMenuButton();
	}

	static void AfterMainMenu()
	{
		if (!IsWinner())
			return;
		try
		{
			if (wideArt == null && ModUIManager.Instance != null && ModUIManager.Instance.panel != null)
			{
				Image modsPanelImage = ModUIManager.Instance.panel.GetComponent<Image>();
				if (modsPanelImage != null)
					wideArt = modsPanelImage.sprite;
			}
		}
		catch (Exception exception)
		{
			Debug.LogError("[" + modId + "] mod settings menu could not take the Mods panel's picture: " + exception);
		}
		EnsureMenuButton();
	}

	// the way into the window, below Options in the pause menu in game and in the main menu outside
	// without it the moved options are left to the Mods menu's settings window
	static void EnsureMenuButton()
	{
		try
		{
			EscapeUIManager pause = StoreUIManager.Instance != null ? StoreUIManager.Instance.escapeUIManager : null;
			if (pause != null && pause.menuPanel != null)
			{
				// closes the menu, opens and clicks the way its Options button does
				AddMenuButton<EscapeUIManager>(pause.menuPanel.GetComponentsInChildren<Button>(true), "OnOption", () =>
				{
					pause.CloseEscapeMenu();
					Open();
					pause.OnAnyClick();
				});
				return;
			}
			AddMenuButton<GameOptionUIManager>(Object.FindObjectsOfType<Button>(true), "OpenUI", Open);
		}
		catch (Exception exception)
		{
			Debug.LogError("[" + modId + "] mod settings menu could not add its menu button: " + exception);
		}
	}

	// copies the menu's Options button, found by what its click calls, into the slot below it
	static void AddMenuButton<TTarget>(Button[] candidates, string clickMethod, Action onClick) where TTarget : Object
	{
		Button source = null;
		foreach (Button candidate in candidates)
		{
			for (int i = 0; i < candidate.onClick.GetPersistentEventCount(); i++)
			{
				if (candidate.onClick.GetPersistentMethodName(i) == clickMethod && candidate.onClick.GetPersistentTarget(i) is TTarget)
					source = candidate;
			}
		}
		// checked on every options window, so reported once
		if (source == null)
		{
			if (!missingButtonReported)
				Debug.LogError("[" + modId + "] mod settings menu found no Options button to copy, mod options are only in the Mods menu's settings window");
			missingButtonReported = true;
			return;
		}
		Transform column = source.transform.parent;
		if (column.Find(BUTTON_NAME) != null)
			return;

		// built under an inactive holder, so the copied localizers never wake up and write "Options" over the label
		GameObject holder = new GameObject(BUTTON_NAME + " holder");
		holder.SetActive(false);
		GameObject copy = Object.Instantiate(source.gameObject, holder.transform, false);
		copy.name = BUTTON_NAME;
		foreach (TMPLocalizer localizer in copy.GetComponentsInChildren<TMPLocalizer>(true))
			localizer.ChangeFontOnly = true;
		foreach (LocalizeStringEvent localizeEvent in copy.GetComponentsInChildren<LocalizeStringEvent>(true))
			localizeEvent.enabled = false;
		TextMeshProUGUI label = copy.GetComponentInChildren<TextMeshProUGUI>(true);
		if (label != null)
		{
			label.text = Title();
			label.gameObject.AddComponent<ModSettingsMenuLabel>();
		}
		Button button = copy.GetComponent<Button>();
		button.onClick = new Button.ButtonClickedEvent();
		button.onClick.AddListener(() => onClick());
		copy.transform.SetParent(column, false);
		copy.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
		Object.Destroy(holder);

		// the column grows by a button, keeping the edge its layout aligns to: pause menu centre, main menu bottom
		RectTransform columnRect = column as RectTransform;
		VerticalLayoutGroup layout = column.GetComponent<VerticalLayoutGroup>();
		if (columnRect != null && layout != null)
		{
			float growth = ((RectTransform)source.transform).rect.height + layout.spacing;
			float keptEdge = 1f - (int)layout.childAlignment / 3 * 0.5f;
			columnRect.sizeDelta += new Vector2(0f, growth);
			columnRect.anchoredPosition += new Vector2(0f, growth * (columnRect.pivot.y - keptEdge));
		}
	}
}

// lights a row under the pointer through its backdrop
// only enter and exit, so the scroll wheel and drags still reach the scroll view
internal class ModSettingsRowHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	internal Image backdrop;
	protected Color idleColor = Color.clear;
	protected Color hoverColor = ModSettingsMenu.rowHoverColor;
	protected bool hovered;

	// the backdrop shows the idle colour at once, not only after the first exit
	internal void SetColors(Color idle, Color hover)
	{
		idleColor = idle;
		hoverColor = hover;
		if (backdrop != null)
			backdrop.color = idleColor;
	}

	public virtual void OnPointerEnter(PointerEventData eventData)
	{
		hovered = true;
		if (backdrop != null)
			backdrop.color = hoverColor;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		hovered = false;
		if (backdrop != null)
			backdrop.color = idleColor;
	}
}

// a mod list row also darkens while the left button holds it, as the game's ButtonTextColor dims a pressed button's text
// its own type, a press handler on an options row would keep the press from the window's drag handler behind it
// the list rows' Button already takes the press, so nothing changes there
// the row is its own drag target: a drag starting on another object ends the press with a pointer up and no click
// so a press that moves a few pixels still clicks, the list scrolls by wheel and scrollbar only
internal class ModSettingsListRowHover : ModSettingsRowHover, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
	bool pressed;

	// back over the row with the button still held, a release here still clicks
	public override void OnPointerEnter(PointerEventData eventData)
	{
		base.OnPointerEnter(eventData);
		if (pressed && backdrop != null)
			backdrop.color = ModSettingsMenu.listRowPressColor;
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		if (eventData.button != PointerEventData.InputButton.Left)
			return;
		pressed = true;
		if (backdrop != null)
			backdrop.color = ModSettingsMenu.listRowPressColor;
	}

	// the pressed row gets the release wherever the pointer is
	public void OnPointerUp(PointerEventData eventData)
	{
		if (eventData.button != PointerEventData.InputButton.Left)
			return;
		pressed = false;
		if (backdrop != null)
			backdrop.color = hovered ? hoverColor : idleColor;
	}

	public void OnDrag(PointerEventData eventData)
	{
	}
}

// a scrollbar with nothing to scroll keeps its track, the handle would fill all of it and read as a full bar
internal class ModSettingsScrollTrack : MonoBehaviour
{
	internal Scrollbar bar;
	internal Image handle;

	void LateUpdate()
	{
		if (bar != null && handle != null)
			handle.enabled = bar.size < 0.999f;
	}
}

// a hosted slider's number, which the Mods menu's settings window lacks
// polled, its Reset and Apply move the slider without notify
internal class ModSettingsSliderReadout : MonoBehaviour
{
	internal Slider slider;
	internal TextMeshProUGUI text;
	// the hosted mod's own from its csv, {0} the value
	internal string format;
	float shown = float.NaN;

	void LateUpdate()
	{
		if (slider == null || text == null || slider.value == shown)
			return;
		shown = slider.value;
		if (format != null)
		{
			string formatted = string.Format(CultureInfo.InvariantCulture, format, slider.wholeNumbers ? (object)Mathf.RoundToInt(shown) : shown);
			// a format may name the value in another script, which needs the game's font for it
			if (ScriptFontSwap.FontForText(formatted) != null)
				ScriptFontSwap.Apply(text, formatted);
			else
				text.text = formatted;
			return;
		}
		// whole numbers rounded as the options window shows them, fewer decimals the wider the range
		float span = slider.maxValue - slider.minValue;
		text.text = slider.wholeNumbers ? Mathf.RoundToInt(shown).ToString(CultureInfo.InvariantCulture) : shown.ToString(span >= 100f ? "0" : span >= 10f ? "0.#" : "0.##", CultureInfo.InvariantCulture);
	}
}

// greys this copy's mod's settings while their ActiveWhen rules are false, in the Mods menu's settings window and on a hosted page alike
// polled: nothing tells a mod the window opened, it puts no listener on its controls and its Reset moves them without notify
internal class ModSettingsGreying : MonoBehaviour
{
	internal string modId;
	string windowId;
	CustomUIWindow window;
	readonly ModSettingsPending pending = new ModSettingsPending();
	// shown greyed, so only a change touches a control and one locked for another reason stays locked
	readonly HashSet<string> greyed = new HashSet<string>();
	// reported once a session and left usable
	readonly HashSet<string> givenUp = new HashSet<string>();

	void LateUpdate()
	{
		if (window == null || !window.IsAlive)
		{
			if (windowId == null)
				windowId = ModConfigWindow.WINDOW_ID_PREFIX + modId;
			window = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(windowId) : null;
			if (window == null || !window.IsAlive)
			{
				window = null;
				return;
			}
			// a new window's controls start usable, each also under its options id so an options row's rule reads it
			pending.modId = modId;
			pending.settings.Clear();
			greyed.Clear();
			ModConfig config = ModConfig.Find(modId);
			if (config != null)
			{
				foreach (ConfigEntry entry in config.Entries)
				{
					CustomUIElement control = window.Get(entry.Key);
					if (control == null)
						continue;
					pending.settings[entry.Key] = (control, entry.Choices);
					pending.settings[modId + ":" + entry.Key] = (control, entry.Choices);
				}
			}
		}

		foreach (KeyValuePair<string, Func<ModSettingsPending, bool>> rule in ModSettingsMenu.activeRules)
		{
			if (givenUp.Contains(rule.Key))
				continue;
			if (!pending.settings.TryGetValue(rule.Key, out (CustomUIElement control, string[] choices) setting))
			{
				givenUp.Add(rule.Key);
				Debug.LogWarning("[" + modId + "] mod settings menu skips the rule for " + rule.Key + ", the settings window has no such setting");
				continue;
			}
			CustomUIElement control = setting.control;
			if (control.root == null)
				continue;
			bool active;
			try
			{
				active = rule.Value(pending);
			}
			catch (Exception exception)
			{
				givenUp.Add(rule.Key);
				Debug.LogError("[" + modId + "] mod settings menu leaves " + rule.Key + " usable, its rule threw: " + exception);
				active = true;
			}
			bool changed = active ? greyed.Remove(rule.Key) : greyed.Add(rule.Key);
			if (!changed)
				continue;
			control.SetInteractable(active);
			// its row with the label, or the control alone where a mod's patch keeps it outside any row
			Transform faded = control.root.transform.parent;
			if (faded == null || faded.name != "row")
				faded = control.root.transform;
			CanvasGroup fade = faded.GetComponent<CanvasGroup>();
			if (fade == null)
				fade = faded.gameObject.AddComponent<CanvasGroup>();
			fade.alpha = active ? 1f : ModSettingsMenu.FADED_ALPHA;
		}
	}
}

// a settings window's controls as the player left them, before Apply, for ActiveWhen's rules
// GetBool, GetFloat and GetIndex as GameOptionRegistry.IPendingValues has them, so an options row's rule moves over
// a setting by its key or as "<mod id>:<key>", one the window lacks reads false, 0, -1 or "" as in the options window
internal class ModSettingsPending
{
	internal string modId;
	// by both names, a dropdown's with Define's choices
	internal readonly Dictionary<string, (CustomUIElement control, string[] choices)> settings = new Dictionary<string, (CustomUIElement, string[])>();
	readonly HashSet<string> warnedKeys = new HashSet<string>();

	internal bool GetBool(string key) => Find(key).control?.GetBool() ?? false;
	internal float GetFloat(string key) => Find(key).control?.GetFloat() ?? 0f;
	// a dropdown's position among Define's choices
	internal int GetIndex(string key) => Find(key).control?.GetIndex() ?? -1;
	// a text box's text
	internal string GetString(string key) => Find(key).control?.GetString() ?? "";

	// a dropdown's choice as Define got it, an enum value by its name, whatever the dropdown shows
	internal string GetChoice(string key)
	{
		(CustomUIElement control, string[] choices) setting = Find(key);
		int index = setting.control?.GetIndex() ?? -1;
		return setting.choices != null && index >= 0 && index < setting.choices.Length ? setting.choices[index] : "";
	}

	// a mistyped key would read as unset for good, so it is reported once a session
	(CustomUIElement control, string[] choices) Find(string key)
	{
		if (key != null && settings.TryGetValue(key, out (CustomUIElement control, string[] choices) setting))
			return setting;
		if (warnedKeys.Add(key ?? ""))
			Debug.LogWarning("[" + modId + "] mod settings menu reads " + key + " for a rule, the settings window has no such setting");
		return (null, null);
	}
}

// keeps the copied menu button's text in the current language, its own localizer only swaps the font
internal class ModSettingsMenuLabel : MonoBehaviour
{
	string shownLocale;

	void Update()
	{
		string locale = LocHelper.GetCurrentLocaleCode();
		if (locale == shownLocale)
			return;
		shownLocale = locale;
		GetComponent<TextMeshProUGUI>().text = ModSettingsMenu.Title();
	}
}