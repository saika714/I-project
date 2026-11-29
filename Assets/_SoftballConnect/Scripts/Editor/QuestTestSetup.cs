using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SoftballConnect.Editor
{
    public static class QuestTestSetup
    {
        const string ScenePath = "Assets/_SoftballConnect/Scenes/QuestTest.unity";

        [MenuItem("Softball Connect/Quest Test/Open Test Scene")]
        public static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Softball Connect/Quest Test/Use Test Scene List")]
        public static void UseTestSceneList()
        {
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.path != ScenePath).ToList();
            foreach (var scene in scenes) scene.enabled = false;
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        [MenuItem("Softball Connect/Quest Game/Open VR Game Scene")]
        public static void OpenVRGameScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene("Assets/_SoftballConnect/Scenes/Stadium_VR.unity");
        }

        [MenuItem("Softball Connect/Quest Game/Use VR Game Scene List")]
        public static void UseVRGameSceneList()
        {
            bool questSupport = false, controller = false;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/XR/Settings/OpenXR Package Settings.asset"))
            {
                if (asset.name != "MetaQuestFeature Android" && asset.name != "MetaQuestTouchPlusControllerProfile Android") continue;
                var serialized = new SerializedObject(asset);
                var enabled = serialized.FindProperty("m_enabled");
                if (enabled == null) continue;
                enabled.boolValue = true;
                serialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(asset);
                questSupport |= asset.name == "MetaQuestFeature Android";
                controller |= asset.name == "MetaQuestTouchPlusControllerProfile Android";
            }
            if (!questSupport || !controller)
                throw new System.InvalidOperationException("Quest support or Touch Plus profile is missing. Configure Android OpenXR settings first.");
            AssetDatabase.SaveAssets();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(
                "Assets/_SoftballConnect/Scenes/Stadium_VR.unity", true) };
        }

        [MenuItem("Softball Connect/Quest Test/Restore PC Scene List")]
        public static void RestorePCSceneList()
        {
            string[] names = { "Bootstrap", "MainMenu", "Stadium_PC" };
            EditorBuildSettings.scenes = names.Select(name => new EditorBuildSettingsScene(
                "Assets/_SoftballConnect/Scenes/" + name + ".unity", true)).ToArray();
        }
    }
}
