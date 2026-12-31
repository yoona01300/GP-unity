using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightFishing.EditorTools
{
    public static class NFBuilder
    {
        private const string Folder = "Assets/NightFishing/Scenes";
        private const string ProfilePath = "Assets/NightFishing/NightSeaVolume.asset";

        [MenuItem("Tools/Night Fishing/Build All 4 Scenes")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            var list = new EditorBuildSettingsScene[4];
            for (int i = 0; i < 4; i++)
            {
                NFKind kind = (NFKind)i;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                camGo.transform.position = new Vector3(0, 0, -10);
                Camera cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5.4f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.02f, 0.04f, 0.12f);
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

                Volume volume = new GameObject("Global Volume").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = Profile();

                new GameObject("NightFishing").AddComponent<NFScene>().kind = kind;

                string path = $"{Folder}/NF_{kind}.unity";
                EditorSceneManager.SaveScene(scene, path);
                list[i] = new EditorBuildSettingsScene(path, true);
            }
            EditorBuildSettings.scenes = list;
            EditorSceneManager.OpenScene($"{Folder}/NF_Title.unity");
            Debug.Log("밤낚시 씬 4개 생성 완료! Play 버튼을 눌러 주세요.");
        }

        private static VolumeProfile Profile()
        {
            VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (p != null) return p;
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, ProfilePath);

            Bloom bloom = Add<Bloom>(p);               // 달, 별, 등불 번짐
            bloom.threshold.Override(0.72f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(0.82f, 0.9f, 1f));

            Vignette vignette = Add<Vignette>(p);      // 가장자리를 어둡게
            vignette.color.Override(new Color(0f, 0.02f, 0.08f));
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.6f);

            ColorAdjustments color = Add<ColorAdjustments>(p);
            color.postExposure.Override(0.08f);
            color.contrast.Override(10f);
            color.saturation.Override(8f);
            color.colorFilter.Override(new Color(0.92f, 0.95f, 1f));

            SplitToning tone = Add<SplitToning>(p);    // 그림자는 남색, 밝은 곳은 따뜻하게
            tone.shadows.Override(new Color(0.3f, 0.4f, 0.65f));
            tone.highlights.Override(new Color(0.65f, 0.55f, 0.42f));

            FilmGrain grain = Add<FilmGrain>(p);
            grain.intensity.Override(0.12f);

            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        private static T Add<T>(VolumeProfile p) where T : VolumeComponent
        {
            T c = p.Add<T>(false);
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }
    }
}
