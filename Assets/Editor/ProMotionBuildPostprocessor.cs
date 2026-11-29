#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

public static class ProMotionBuildPostprocessor
{
	[PostProcessBuild(900)]
	public static void AllowHighRefreshRates(BuildTarget target, string buildPath)
	{
		if (target != BuildTarget.iOS) return;
		string plistPath = Path.Combine(buildPath, "Info.plist");
		if (!File.Exists(plistPath)) return;

		PlistDocument plist = new PlistDocument();
		plist.ReadFromFile(plistPath);
		plist.root.SetBoolean("CADisableMinimumFrameDurationOnPhone", true);
		plist.WriteToFile(plistPath);
	}
}
#endif
