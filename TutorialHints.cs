using UnityEngine;

// Brings back the early-access "hide in-game tutorial hints" option.
//
// The final game still has the code and the saved setting (Options_HideTutorialIngame, read by
// State_OptionsGame and honoured by PermaGUI.ToggleIngameTutorial) but the toggle was removed
// from the options screen. This flips the same setting from the mod options menu.
public static class TutorialHints
{
	private const string HideKey = "Options_HideTutorialIngame";

	public static bool IsHidden()
	{
		return PlayerPrefs.GetInt(HideKey, 0) == 1;
	}

	public static void Toggle()
	{
		bool hide = !IsHidden();
		PlayerPrefs.SetInt(HideKey, hide ? 1 : 0);
		PlayerPrefs.Save();
		State_OptionsGame options = Object.FindObjectOfType<State_OptionsGame>();
		if (options != null)
		{
			options.showTutorialDuringFirstBatchLevels = !hide;
		}
		if (hide && Singleton<PermaGUI>.SP != null)
		{
			// Hide whatever is on screen right now; un-hiding takes effect the next time the game shows them.
			Singleton<PermaGUI>.SP.ToggleIngameTutorial(state: false);
		}
	}
}
