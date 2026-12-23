using System.Collections.Generic;
using UnityEngine;

// Gameplay version of the replay input display (GUI_ReplayMode).
//
// The look comes from the replay screen itself: at runtime we clone the GUI panel that holds the
// replay screen's arrow/jump/ability sprites into the in-game GUI, so it is identical to what you
// see in replays. Instead of reading ReplayFrame inputs it reads the live player input
// (PlatformerPhysics.input), which is exactly what ReplayRecorder records. That input already
// merges keyboard and controller, so both are shown.
//
// Like the replay display, the up arrow is not driven (the replay display never lights it either).
//
// Toggled from mod options (key 4). Off by default. Shown on the in-game screen only.
public class GameplayInputDisplay : MonoBehaviour
{
	private const string EnabledKey = "GameplayInputDisplay";

	private const int MaxBuildAttempts = 3;

	private GameObject root;

	private UISprite downArrow;

	private UISprite leftArrow;

	private UISprite rightArrow;

	private UISprite jumpKey;

	private UISprite abilityKey;

	private PlatformerPhysics physics;

	private int buildAttempts;

	private float nextBuildTime;

	public static bool IsEnabled()
	{
		return PlayerPrefs.GetInt(EnabledKey, 0) == 1;
	}

	public static void Toggle()
	{
		PlayerPrefs.SetInt(EnabledKey, IsEnabled() ? 0 : 1);
		PlayerPrefs.Save();
	}

	private void Update()
	{
		if (!IsEnabled())
		{
			if (root != null && root.activeSelf)
			{
				root.SetActive(false);
			}
			return;
		}
		if (Singleton<GUIManager>.SP == null || Singleton<GUIManager>.SP.GetCurrentScreenName() != GUIManager.GUIScreens.GUIScreen_InGame)
		{
			// The clone lives under the in-game screen, which hides it on every other screen.
			return;
		}
		if (root == null)
		{
			if (buildAttempts >= MaxBuildAttempts || Time.realtimeSinceStartup < nextBuildTime)
			{
				return;
			}
			buildAttempts++;
			nextBuildTime = Time.realtimeSinceStartup + 1f;
			Build();
			if (root == null)
			{
				return;
			}
		}
		if (!root.activeSelf)
		{
			root.SetActive(true);
		}
		UpdateInputs();
	}

	private void UpdateInputs()
	{
		GameObject player = Singleton<PlayerManager>.SP.GetPlayer();
		if (player == null)
		{
			SetAll(false, 0f);
			return;
		}
		if (physics == null || physics.gameObject != player)
		{
			physics = player.GetComponent<PlatformerPhysics>();
		}
		if (physics == null || physics.input == null)
		{
			SetAll(false, 0f);
			return;
		}
		PlatformerInput input = physics.input;
		SetSpriteState(jumpKey, input.jumpInput);
		SetSpriteState(abilityKey, input.abilityInput);
		SetSpriteState(downArrow, input.slideInput);
		SetSpriteState(rightArrow, input.walkInput > 0f);
		SetSpriteState(leftArrow, input.walkInput < 0f);
	}

	private void SetAll(bool state, float walk)
	{
		SetSpriteState(jumpKey, state);
		SetSpriteState(abilityKey, state);
		SetSpriteState(downArrow, state);
		SetSpriteState(rightArrow, walk > 0f);
		SetSpriteState(leftArrow, walk < 0f);
	}

	// Same colours as GUI_ReplayMode.SetSpriteState.
	private static void SetSpriteState(UISprite sprite, bool state)
	{
		if (sprite == null)
		{
			return;
		}
		Color target = state ? Color.green : Color.white;
		if (sprite.color != target)
		{
			sprite.color = target;
		}
	}

	private void Build()
	{
		GUIManager gui = Singleton<GUIManager>.SP;
		GameObject replayScreen = gui.GetGameObjectFromScreenName(GUIManager.GUIScreens.GUIScreen_ReplayMode);
		GameObject inGameScreen = gui.GetGameObjectFromScreenName(GUIManager.GUIScreens.GUIScreen_InGame);
		if (replayScreen == null || inGameScreen == null)
		{
			Fail("replay or in-game GUI screen not found");
			return;
		}

		GUI_ReplayMode src = null;
		State_ReplayMode replayState = Object.FindObjectOfType<State_ReplayMode>();
		if (replayState != null)
		{
			src = replayState.GUIScript;
		}
		if (src == null)
		{
			GUI_ReplayMode[] found = replayScreen.GetComponentsInChildren<GUI_ReplayMode>(true);
			if (found.Length > 0)
			{
				src = found[0];
			}
		}
		if (src == null)
		{
			Fail("GUI_ReplayMode not found");
			return;
		}

		UISprite[] sprites = new UISprite[] { src.upArrow, src.downArrow, src.leftArrow, src.rightArrow, src.jumpKey, src.abilityKey };
		Transform[] spriteTransforms = new Transform[sprites.Length];
		for (int i = 0; i < sprites.Length; i++)
		{
			if (sprites[i] == null)
			{
				Fail("replay sprite " + i + " is not assigned");
				return;
			}
			spriteTransforms[i] = sprites[i].transform;
		}

		// The lowest object containing all six sprites, then up to the panel that is a direct
		// child of the replay screen, so we clone the panel/anchor/layout with them.
		Transform common = CommonAncestor(spriteTransforms);
		Transform screenRoot = replayScreen.transform;
		if (common == null || common == screenRoot || !common.IsChildOf(screenRoot))
		{
			Fail("the replay sprites do not share a panel below the replay screen (common ancestor: " + (common != null ? common.name : "none") + ")");
			return;
		}
		Transform top = common;
		while (top.parent != null && top.parent != screenRoot)
		{
			top = top.parent;
		}
		if (top.parent != screenRoot)
		{
			Fail("could not find the panel containing the replay sprites");
			return;
		}

		GameObject clone = (GameObject)Object.Instantiate(top.gameObject);
		clone.name = "GameplayInputDisplay";
		clone.transform.parent = inGameScreen.transform;
		clone.transform.localPosition = top.localPosition;
		clone.transform.localRotation = top.localRotation;
		clone.transform.localScale = top.localScale;

		// The cloned copy of the replay GUI script must not run (it reacts to Cancel and reads replay data).
		foreach (GUI_ReplayMode script in clone.GetComponentsInChildren<GUI_ReplayMode>(true))
		{
			Object.Destroy(script);
		}
		// Panels of an inactive screen can be left faded out by screen transitions.
		foreach (UIPanel panel in clone.GetComponentsInChildren<UIPanel>(true))
		{
			panel.alpha = 1f;
		}
		// The gameplay screen already has its own timer.
		HideClonedLabel(src.timeLabel, top, clone.transform);
		HideClonedLabel(src.textLabel, top, clone.transform);

		downArrow = FindClone(sprites[1], top, clone.transform);
		leftArrow = FindClone(sprites[2], top, clone.transform);
		rightArrow = FindClone(sprites[3], top, clone.transform);
		jumpKey = FindClone(sprites[4], top, clone.transform);
		abilityKey = FindClone(sprites[5], top, clone.transform);
		if (downArrow == null || leftArrow == null || rightArrow == null || jumpKey == null || abilityKey == null)
		{
			Object.Destroy(clone);
			Fail("could not locate the cloned sprites");
			return;
		}
		// The replay screen also has a button guide (camera angles, slow motion, ...) and other widgets
		// in the same panel. Keep only the input sprites and the objects that hold them.
		List<Transform> keepers = new List<Transform> { downArrow.transform, leftArrow.transform, rightArrow.transform, jumpKey.transform, abilityKey.transform };
		UISprite upClone = FindClone(sprites[0], top, clone.transform);
		if (upClone != null)
		{
			keepers.Add(upClone.transform);
		}
		List<Transform> keep = new List<Transform>();
		foreach (Transform sprite in keepers)
		{
			for (Transform t = sprite; t != null; t = t.parent)
			{
				if (!keep.Contains(t))
				{
					keep.Add(t);
				}
				if (t == clone.transform)
				{
					break;
				}
			}
		}
		List<string> hidden = new List<string>();
		HideUnkept(clone.transform, keep, keepers, hidden);
		SetAll(false, 0f);
		clone.SetActive(true);
		root = clone;
		Debug.Log("GameplayInputDisplay: built from '" + top.name + "' (common ancestor '" + common.name + "'), hid: " + string.Join(", ", hidden.ToArray()));
	}

	// Hides every object that is not an input sprite or one of their ancestors. Everything below a
	// kept sprite (e.g. a key label) stays.
	private static void HideUnkept(Transform node, List<Transform> keep, List<Transform> sprites, List<string> hidden)
	{
		if (sprites.Contains(node))
		{
			return;
		}
		for (int i = 0; i < node.childCount; i++)
		{
			Transform child = node.GetChild(i);
			if (keep.Contains(child))
			{
				HideUnkept(child, keep, sprites, hidden);
			}
			else if (child.gameObject.activeSelf)
			{
				child.gameObject.SetActive(false);
				hidden.Add(child.name);
			}
		}
	}

	private void Fail(string reason)
	{
		Debug.LogWarning("GameplayInputDisplay: " + reason + " (attempt " + buildAttempts + "/" + MaxBuildAttempts + ")");
	}

	private static Transform CommonAncestor(Transform[] transforms)
	{
		Transform candidate = transforms[0];
		while (candidate != null)
		{
			bool containsAll = true;
			foreach (Transform t in transforms)
			{
				if (!t.IsChildOf(candidate))
				{
					containsAll = false;
					break;
				}
			}
			if (containsAll)
			{
				return candidate;
			}
			candidate = candidate.parent;
		}
		return null;
	}

	// The clone has the same child order as the original, so a sibling-index path maps one onto the other.
	private static Transform MapToClone(Transform original, Transform originalRoot, Transform cloneRoot)
	{
		if (original == null || !original.IsChildOf(originalRoot))
		{
			return null;
		}
		List<int> path = new List<int>();
		Transform t = original;
		while (t != originalRoot)
		{
			path.Insert(0, t.GetSiblingIndex());
			t = t.parent;
		}
		Transform result = cloneRoot;
		foreach (int index in path)
		{
			if (index >= result.childCount)
			{
				return null;
			}
			result = result.GetChild(index);
		}
		return result;
	}

	private static UISprite FindClone(UISprite original, Transform originalRoot, Transform cloneRoot)
	{
		Transform mapped = MapToClone(original.transform, originalRoot, cloneRoot);
		return mapped != null ? mapped.GetComponent<UISprite>() : null;
	}

	private static void HideClonedLabel(UILabel original, Transform originalRoot, Transform cloneRoot)
	{
		if (original == null)
		{
			return;
		}
		Transform mapped = MapToClone(original.transform, originalRoot, cloneRoot);
		if (mapped != null)
		{
			mapped.gameObject.SetActive(false);
		}
	}
}
