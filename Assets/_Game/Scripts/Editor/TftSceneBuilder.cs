using Game.View.Tft;
using Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Game.EditorTools
{
    public static class TftSceneBuilder
    {
        private const string ScenePath = "Assets/_Game/Scenes/Tft.unity";

        [MenuItem("Game/TFT/Tạo scene nền móng")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener),
                typeof(UniversalAdditionalCameraData), typeof(PixelPerfectCamera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.625f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.075f, 0.11f, 1f);
            camera.allowHDR = false;
            camera.allowMSAA = false;

            var pixelPerfect = cameraObject.GetComponent<PixelPerfectCamera>();
            pixelPerfect.assetsPPU = 48;
            pixelPerfect.refResolutionX = 960;
            pixelPerfect.refResolutionY = 540;
            pixelPerfect.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            pixelPerfect.cropFrame = PixelPerfectCamera.CropFrame.None;
            // TftCameraFit canh khung nhìn ở runtime; để bật thì Editor in cảnh báo đỏ khi Game view nhỏ hơn 960×540.
            pixelPerfect.enabled = false;

            var boardObject = new GameObject("TFT Board", typeof(HexLayout), typeof(TftBoardView), typeof(TftPrepController), typeof(CombatPlayer), typeof(LocalTftSession));
            var board = boardObject.GetComponent<TftBoardView>();
            var serializedBoard = new SerializedObject(board);
            SetSprite(serializedBoard, "playerTile", "Assets/_Game/Art/Pixel/board/hex_tile.png");
            SetSprite(serializedBoard, "enemyTile", "Assets/_Game/Art/Pixel/board/hex_tile_dark.png");
            SetSprite(serializedBoard, "benchSlot", "Assets/_Game/Art/Pixel/board/bench_slot.png");
            serializedBoard.ApplyModifiedPropertiesWithoutUndo();
            var prep = new SerializedObject(boardObject.GetComponent<TftPrepController>());
            prep.FindProperty("database").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Game.Data.TftDatabase>("Assets/_Game/Data/Tft/Resources/TftDatabase.asset");
            prep.ApplyModifiedPropertiesWithoutUndo();
            var combat = new SerializedObject(boardObject.GetComponent<CombatPlayer>());
            combat.FindProperty("database").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Game.Data.TftDatabase>("Assets/_Game/Data/Tft/Resources/TftDatabase.asset");
            combat.FindProperty("layout").objectReferenceValue = boardObject.GetComponent<HexLayout>();
            SetSprite(combat, "arrowSprite", "Assets/_Game/Art/Pixel/fx/fx_arrow.png");
            SetSprite(combat, "boltSprite", "Assets/_Game/Art/Pixel/fx/fx_bolt.png");
            SetSprite(combat, "fireballSprite", "Assets/_Game/Art/Pixel/fx/fx_fireball.png");
            SetSprite(combat, "slashSprite", "Assets/_Game/Art/Pixel/fx/fx_slash.png");
            SetSprite(combat, "healSprite", "Assets/_Game/Art/Pixel/fx/fx_heal.png");
            combat.ApplyModifiedPropertiesWithoutUndo();
            var session = new SerializedObject(boardObject.GetComponent<LocalTftSession>());
            session.FindProperty("rlPolicyJson").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Data/Tft/combat-l2.json");
            session.ApplyModifiedPropertiesWithoutUndo();

            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safeArea = new GameObject("Safe Area", typeof(RectTransform));
            safeArea.transform.SetParent(canvasObject.transform, false);
            var safeRect = (RectTransform)safeArea.transform;
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = safeRect.offsetMax = Vector2.zero;

            var title = Ui.Text("Title", safeArea.transform, "TFT · C0", 28, new Color(0.88f, 0.91f, 1f));
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(-150f, -18f);
            title.rectTransform.sizeDelta = new Vector2(360f, 44f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[TFT] Created " + ScenePath);
        }

        private static void SetSprite(SerializedObject target, string propertyName, string path)
        {
            target.FindProperty(propertyName).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
