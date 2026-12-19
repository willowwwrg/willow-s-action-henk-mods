using System.Collections.Generic;
using UnityEngine;

// Restores the early-access checkpoint reset skips on The Classic (level 4) and Wall Tricks (level 7).
//
// Both skips depend on level data that was changed after early access (see
// extracted/ea vs extracted/current in the modding tools folder):
//   - the trigger height of the skip checkpoints went from 39 to 22
//   - blocker geometry was added/changed next to those checkpoints
//
// The campaign levels are built from text files (Resources/Levels_Exported/LEVEL-<code>), so the
// patch is applied to that text just before LevelFileLoader parses it. Each patch matches one exact
// line; if a line is not found (e.g. the game updates the level again) it is skipped and a warning
// is logged, so a changed level can never break loading.
//
// Enabled by default. Takes effect the next time a level is loaded.
public static class LevelPatches
{
	private const string EnabledKey = "CheckpointResetSkip";

	private const int TheClassic = 4;

	private const int WallTricks = 7;

	private class Patch
	{
		public int level;

		// Exact line to match (ignored when insertBefore is set).
		public string find;

		// Replacement line, or null to remove the matched line.
		public string replace;

		// When set, 'replace' is inserted before the first line equal to this marker.
		public string insertBefore;
	}

	private static Patch Replace(int level, string find, string replace)
	{
		return new Patch { level = level, find = find, replace = replace };
	}

	private static Patch Remove(int level, string find)
	{
		return new Patch { level = level, find = find, replace = null };
	}

	private static Patch InsertBefore(int level, string marker, string line)
	{
		return new Patch { level = level, insertBefore = marker, replace = line };
	}

	private static readonly Patch[] patches = new Patch[]
	{
		// ---- Wall Tricks: skip is on checkpoint 1 (x=75, y=40) ----
		// Trigger height back to 39 (was lowered to 22).
		Replace(WallTricks, "C,75,40,0,22,1", "C,75,40,0,39,1"),
		// Blockers added after early access.
		Remove(WallTricks, "47,D,82,36,0,1,1,1,-90"),
		Remove(WallTricks, "47,D,139,67,0,1,1,1,0"),
		Remove(WallTricks, "43,F,70,40,0,1,1,1,1,0,0"),
		Remove(WallTricks, "43,F,136,50,0,1,1,1,1,0,0"),
		Remove(WallTricks, "43,F,147,50,0,1,1,1,1,0,0"),
		Remove(WallTricks, "48,F,65,40,0,1,1,1,1,0,0"),

		// ---- The Classic: skip is on checkpoint 2 (x=103, y=51) ----
		// Trigger height back to 39 (was lowered to 22).
		Replace(TheClassic, "C,103,51,0,22,1", "C,103,51,0,39,1"),
		// Blocker added after early access.
		Remove(TheClassic, "47,D,110,51,0,1,1,1,0"),
		// These two pieces at x=108 were support objects in early access and are solid blocks now.
		Remove(TheClassic, "39,D,108,27,0,1,1,1,-90"),
		Remove(TheClassic, "39,D,108,9,0,1,1,1,-90"),
		InsertBefore(TheClassic, "SP", "39,F,108,27,0,1,1,1,1,0,270"),
		InsertBefore(TheClassic, "SP", "32,F,108,9,0,1,1,1,1,0,270"),
	};

	public static bool IsEnabled()
	{
		return PlayerPrefs.GetInt(EnabledKey, 1) == 1;
	}

	public static void Toggle()
	{
		PlayerPrefs.SetInt(EnabledKey, IsEnabled() ? 0 : 1);
		PlayerPrefs.Save();
	}

	// Takes the level's text and returns it with the patches for this level applied (if enabled).
	public static string Apply(int levelCode, string text)
	{
		if (!IsEnabled() || string.IsNullOrEmpty(text))
		{
			return text;
		}
		List<string> lines = new List<string>(text.Split('\n'));
		int total = 0;
		int applied = 0;
		foreach (Patch patch in patches)
		{
			if (patch.level != levelCode)
			{
				continue;
			}
			total++;
			if (ApplyPatch(lines, patch))
			{
				applied++;
			}
			else
			{
				Debug.LogWarning("LevelPatches: level " + levelCode + " line not found, skipped: " + (patch.insertBefore != null ? ("insert before " + patch.insertBefore + ": " + patch.replace) : patch.find));
			}
		}
		if (total == 0)
		{
			return text;
		}
		Debug.Log("LevelPatches: level " + levelCode + " applied " + applied + "/" + total + " patches");
		return string.Join("\n", lines.ToArray());
	}

	private static bool ApplyPatch(List<string> lines, Patch patch)
	{
		for (int i = 0; i < lines.Count; i++)
		{
			string line = lines[i];
			bool hasCR = line.EndsWith("\r");
			string bare = hasCR ? line.Substring(0, line.Length - 1) : line;
			string eol = hasCR ? "\r" : string.Empty;
			if (patch.insertBefore != null)
			{
				if (bare == patch.insertBefore)
				{
					lines.Insert(i, patch.replace + eol);
					return true;
				}
				continue;
			}
			if (bare != patch.find)
			{
				continue;
			}
			if (patch.replace == null)
			{
				lines.RemoveAt(i);
			}
			else
			{
				lines[i] = patch.replace + eol;
			}
			return true;
		}
		return false;
	}
}
