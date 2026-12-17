using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

namespace TowerWar.EditorTools
{
    /// <summary>
    /// Menu: Tower War > Projeyi Kur
    /// Sprite ayarlari, animasyonlar, materyaller, 8 LevelData, prefab'lar ve oynanabilir sahneyi uretir.
    /// Tekrar calistirilabilir: LevelData / gorsel set / materyal / animasyon varsa dokunmaz,
    /// prefab'lari ve sahneyi yeniden uretir.
    /// </summary>
    public static class TowerWarBuilder
    {
        private const string Root = "Assets/TowerWar";
        private const string Art = Root + "/Art";
        private const string Generated = Root + "/Generated";
        private const string PrefabFolder = Root + "/Prefabs";
        private const string LevelFolder = Root + "/Levels";
        private const string ScenePath = Root + "/Scenes/Game.unity";

        private const float TowerPixelsPerUnit = 300f;
        private const float UnitPixelsPerUnit = 250f;
        private const float MapPixelsPerUnit = 102.4f; // 2048 px = 20 birim
        private const int WalkFrames = 8;
        private const float WalkFrameRate = 14f;

        private static readonly Color BlueColor = new Color(0.20f, 0.56f, 0.95f);
        private static readonly Color RedColor = new Color(0.90f, 0.22f, 0.20f);
        private static readonly Color GrayColor = new Color(0.62f, 0.64f, 0.67f);

        [MenuItem("Tower War/Projeyi Kur", false, 0)]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Tower War: once Play modundan cikin.");
                return;
            }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EnsureTextMeshProResources()) return;
            RenderPipelineSetup.Ensure();

            foreach (string folder in new[] { Generated, PrefabFolder, LevelFolder, Root + "/Scenes" }) EnsureFolder(folder);

            // Sahne en basta acilir: NewScene, C# degiskeninde tutulan kullanilmayan asset'leri bellekten atabilir.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigureTextures();
            Material spriteMaterial = CreateSpriteMaterial();
            Material lineMaterial = CreateLineMaterial();
            TowerVisualSet visuals = CreateVisualSet();
            List<LevelData> levels = CreateLevels();

            Unit blueUnit = CreateUnitPrefab("Blue", spriteMaterial);
            Unit redUnit = CreateUnitPrefab("Red", spriteMaterial);
            Tower towerPrefab = CreateTowerPrefab(visuals, spriteMaterial);
            ConnectionLine linePrefab = CreateLinePrefab(lineMaterial);

            BuildScene(scene, visuals, levels, towerPrefab, linePrefab, blueUnit, redUnit, spriteMaterial, lineMaterial);
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("Tower War: kurulum tamamlandi. Play'e basabilirsiniz (" + ScenePath + ").");
        }

        [MenuItem("Tower War/Kayitli Ilerlemeyi Sifirla", false, 20)]
        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey("TowerWar.CurrentLevel");
            Debug.Log("Tower War: ilerleme sifirlandi.");
        }

        // ------------------------------------------------------------ TextMeshPro

        private static bool EnsureTextMeshProResources()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset")) return true;

            // Unity 6: TMP, uGUI paketinin icinde. Unity 2022: ayri paket.
            foreach (string package in new[] { "com.unity.ugui", "com.unity.textmeshpro" })
            {
                UnityEditor.PackageManager.PackageInfo info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + package);
                if (info == null) continue;
                string path = info.resolvedPath + "/Package Resources/TMP Essential Resources.unitypackage";
                if (!File.Exists(path)) continue;
                // AssetDatabase.ImportPackage eszamansizdir; komut satirinda da calissin diye dogrudan aciyoruz.
                UnityPackageExtractor.Extract(path);
                AssetDatabase.Refresh();
                return true;
            }

            string message = "TextMeshPro kaynaklari bulunamadi.\n\nWindow > TextMeshPro > Import TMP Essential Resources adimini calistirip tekrar deneyin.";
            if (Application.isBatchMode) throw new FileNotFoundException(message);
            EditorUtility.DisplayDialog("Tower War", message, "Tamam");
            return false;
        }

        // ------------------------------------------------------------ Dokular

        private static void ConfigureTextures()
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            // 512x736 tuval: kule tabaninin merkezi alttan 64 px yukarida.
            Vector2 towerPivot = new Vector2(0.5f, 64f / 736f);
            foreach (string team in new[] { "Blue", "Red", "Gray" })
                for (int tier = 1; tier <= GameRules.MaxTier; tier++)
                    ConfigureSprite(TowerTexture(team, tier), TowerPixelsPerUnit, towerPivot, Vector4.zero, TextureWrapMode.Clamp, true);

            foreach (string team in new[] { "Blue", "Red" })
                ConfigureSprite(UnitTexture(team), UnitPixelsPerUnit, center, Vector4.zero, TextureWrapMode.Clamp, true);

            foreach (string map in new[] { "Forest", "Autumn", "Winter", "Dusk" })
                ConfigureSprite(MapTexture(map), MapPixelsPerUnit, center, Vector4.zero, TextureWrapMode.Clamp, false);

            ConfigureSprite(Ui("FlowArrow"), 100f, center, Vector4.zero, TextureWrapMode.Repeat, true);
            ConfigureSprite(Ui("SlotFull"), 300f, center, Vector4.zero, TextureWrapMode.Clamp, true);
            ConfigureSprite(Ui("SlotEmpty"), 300f, center, Vector4.zero, TextureWrapMode.Clamp, true);
            ConfigureSprite(Ui("SelectRing"), 140f, center, Vector4.zero, TextureWrapMode.Clamp, true);
            ConfigureSprite(Ui("LevelBadge"), 190f, center, Vector4.zero, TextureWrapMode.Clamp, true);
            ConfigureSprite(Ui("Restart"), 100f, center, Vector4.zero, TextureWrapMode.Clamp, true);
            ConfigureSprite(Ui("Panel"), 100f, center, new Vector4(40f, 40f, 40f, 40f), TextureWrapMode.Clamp, false);
        }

        private static void ConfigureSprite(string path, float pixelsPerUnit, Vector2 pivot, Vector4 border, TextureWrapMode wrap, bool mipmaps)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("Tower War gorseli eksik: " + path);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = mipmaps;
            importer.wrapMode = wrap;
            importer.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.maxTextureSize = 2048;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static string TowerTexture(string team, int tier) { return Art + "/Towers/Tower_" + team + "_" + tier + ".png"; }
        private static string UnitTexture(string team) { return Art + "/Units/Unit_" + team + "_Walk.png"; }
        private static string MapTexture(string map) { return Art + "/Backgrounds/Map_" + map + ".jpg"; }
        private static string Ui(string name) { return Art + "/UI/" + name + ".png"; }
        private static Sprite UiSprite(string name) { return Load<Sprite>(Ui(name)); }

        // ------------------------------------------------------------ Materyaller ve veri

        private static Material CreateSpriteMaterial()
        {
            // Isiksiz sprite materyali: sahnede Global Light 2D olmasa da kararmaz.
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            return LoadOrCreate(Generated + "/SpriteUnlit.mat", () => new Material(shader));
        }

        private static Material CreateLineMaterial()
        {
            return LoadOrCreate(Generated + "/FlowLine.mat", () =>
            {
                Material material = new Material(Load<Shader>(Root + "/Shaders/FlowLine.shader"));
                material.SetTexture("_MainTex", Load<Texture2D>(Ui("FlowArrow")));
                return material;
            });
        }

        private static TowerVisualSet CreateVisualSet()
        {
            return LoadOrCreate(Root + "/TowerVisuals.asset", () =>
            {
                TowerVisualSet set = ScriptableObject.CreateInstance<TowerVisualSet>();
                FillVisual(set.blue, "Blue", BlueColor);
                FillVisual(set.red, "Red", RedColor);
                FillVisual(set.neutral, "Gray", GrayColor);
                return set;
            });
        }

        private static void FillVisual(TowerVisualSet.TeamVisual visual, string team, Color color)
        {
            visual.color = color;
            visual.tierSprites = new Sprite[GameRules.MaxTier];
            for (int i = 0; i < GameRules.MaxTier; i++) visual.tierSprites[i] = Load<Sprite>(TowerTexture(team, i + 1));
        }

        private static List<LevelData> CreateLevels()
        {
            List<LevelData> result = new List<LevelData>();
            for (int i = 0; i < LevelCatalog.Levels.Length; i++)
            {
                LevelCatalog.Entry entry = LevelCatalog.Levels[i];
                result.Add(LoadOrCreate(LevelFolder + "/Level_" + (i + 1).ToString("00") + ".asset", () =>
                {
                    LevelData data = ScriptableObject.CreateInstance<LevelData>();
                    data.displayName = entry.Name;
                    data.background = Load<Sprite>(MapTexture(entry.Map));
                    data.towers = entry.Towers;
                    data.aiStartDelay = entry.StartDelay;
                    data.aiThinkInterval = entry.ThinkInterval;
                    data.aiActionsPerThink = entry.Actions;
                    data.aiRandomness = entry.Randomness;
                    return data;
                }));
            }
            return result;
        }

        // ------------------------------------------------------------ Prefab'lar

        private static Unit CreateUnitPrefab(string team, Material material)
        {
            Sprite[] frames = new Sprite[WalkFrames];
            Texture2D sheet = Load<Texture2D>(UnitTexture(team));
            float cell = sheet.width / (float)WalkFrames;
            for (int i = 0; i < WalkFrames; i++)
            {
                int index = i;
                frames[i] = LoadOrCreate(Generated + "/Unit_" + team + "_Walk_" + i + ".asset", () =>
                    Sprite.Create(sheet, new Rect(index * cell, 0f, cell, sheet.height),
                        new Vector2(84f / 192f, 14f / 192f), UnitPixelsPerUnit, 0, SpriteMeshType.FullRect));
            }

            AnimationClip clip = LoadOrCreate(Generated + "/Unit_" + team + "_Walk.anim", () => CreateWalkClip(frames));
            string controllerPath = Generated + "/Unit_" + team + ".controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(controllerPath, clip);

            GameObject go = new GameObject("Unit_" + team);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sharedMaterial = material;
            Animator animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            Unit unit = go.AddComponent<Unit>();
            Wire(unit, "spriteRenderer", renderer);
            Wire(unit, "animator", animator);
            return SavePrefab(go).GetComponent<Unit>();
        }

        private static AnimationClip CreateWalkClip(Sprite[] frames)
        {
            AnimationClip clip = new AnimationClip { frameRate = WalkFrameRate };
            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / WalkFrameRate, value = frames[i] };
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static Tower CreateTowerPrefab(TowerVisualSet visuals, Material material)
        {
            GameObject go = new GameObject("Tower");
            SpriteRenderer ring = AddSprite(go.transform, "SelectionRing", UiSprite("SelectRing"), material, SortingOrders.Ring, Vector2.zero);
            ring.enabled = false;
            SpriteRenderer body = AddSprite(go.transform, "Body", visuals.GetSprite(Team.Neutral, 1), material, 2000, Vector2.zero);

            GameObject label = new GameObject("Label");
            label.transform.SetParent(go.transform, false);
            label.transform.localPosition = new Vector3(0f, visuals.GetLabelHeight(1), 0f);
            SpriteRenderer badge = AddSprite(label.transform, "Badge", UiSprite("LevelBadge"), material, SortingOrders.Label, Vector2.zero);

            GameObject textObject = new GameObject("LevelText");
            TextMeshPro text = textObject.AddComponent<TextMeshPro>(); // RectTransform'u da ekler
            textObject.transform.SetParent(label.transform, false);
            text.rectTransform.sizeDelta = new Vector2(1.2f, 0.4f);
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 2.8f;
            text.fontStyle = FontStyles.Bold;
            text.color = Color.white;
            text.text = "1";
            text.GetComponent<MeshRenderer>().sortingOrder = SortingOrders.Label + 1;

            SpriteRenderer[] slots = new SpriteRenderer[GameRules.MaxTier];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = AddSprite(go.transform, "Slot_" + (i + 1), UiSprite("SlotEmpty"), material, SortingOrders.Label, new Vector2(0f, -0.3f));

            Tower tower = go.AddComponent<Tower>();
            Wire(tower, "visuals", visuals);
            Wire(tower, "body", body);
            Wire(tower, "selectionRing", ring);
            Wire(tower, "label", label.transform);
            Wire(tower, "labelBadge", badge);
            Wire(tower, "levelText", text);
            Wire(tower, "slotFull", UiSprite("SlotFull"));
            Wire(tower, "slotEmpty", UiSprite("SlotEmpty"));
            WireArray(tower, "slotIcons", slots);
            return SavePrefab(go).GetComponent<Tower>();
        }

        private static ConnectionLine CreateLinePrefab(Material material)
        {
            GameObject go = new GameObject("ConnectionLine");
            LineRenderer renderer = AddLine(go, material, 0.34f);
            ConnectionLine line = go.AddComponent<ConnectionLine>();
            Wire(line, "lineRenderer", renderer);
            return SavePrefab(go).GetComponent<ConnectionLine>();
        }

        private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Material material, int order, Vector2 position)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static LineRenderer AddLine(GameObject go, Material material, float width)
        {
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.textureMode = LineTextureMode.Stretch; // uv.x = 0..1; tekrar sayisini shader ayarlar
            line.alignment = LineAlignment.View;
            line.startWidth = width;
            line.endWidth = width;
            line.positionCount = 2;
            line.sortingOrder = SortingOrders.Line;
            return line;
        }

        private static GameObject SavePrefab(GameObject go)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/" + go.name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------ Sahne

        private static void BuildScene(Scene scene, TowerVisualSet visuals, List<LevelData> levels, Tower towerPrefab, ConnectionLine linePrefab,
                                       Unit blueUnit, Unit redUnit, Material spriteMaterial, Material lineMaterial)
        {
            SpriteRenderer background = AddSprite(new GameObject("World").transform, "Background", levels[0].background,
                spriteMaterial, SortingOrders.Background, Vector2.zero);
            Transform world = background.transform.parent;

            GameObject cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.625f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.22f, 0.33f, 0.18f);
            cameraObject.AddComponent<AudioListener>();
            Wire(cameraObject.AddComponent<CameraFitter>(), "background", background);

            Transform towerRoot = new GameObject("Towers").transform;
            towerRoot.SetParent(world, false);
            ConnectionManager connections = AddChild<ConnectionManager>(world, "Connections");
            Wire(connections, "linePrefab", linePrefab);
            Wire(connections, "visuals", visuals);

            UnitPool pool = AddChild<UnitPool>(world, "Units");
            Wire(pool, "bluePrefab", blueUnit);
            Wire(pool, "redPrefab", redUnit);

            Transform systems = new GameObject("Systems").transform;
            LevelManager levelManager = AddChild<LevelManager>(systems, "LevelManager");
            WireArray(levelManager, "levels", levels.ToArray());
            Wire(levelManager, "towerPrefab", towerPrefab);
            Wire(levelManager, "towerRoot", towerRoot);
            Wire(levelManager, "background", background);
            Wire(levelManager, "connections", connections);
            Wire(levelManager, "unitPool", pool);

            EnemyAI enemy = AddChild<EnemyAI>(systems, "EnemyAI");
            Wire(enemy, "levelManager", levelManager);
            Wire(enemy, "connections", connections);

            InputController input = AddChild<InputController>(systems, "InputController");
            Wire(input, "worldCamera", camera);
            Wire(input, "levelManager", levelManager);
            Wire(input, "connections", connections);
            Wire(input, "previewLine", AddHelperLine(input.transform, "PreviewLine", lineMaterial, 0.34f, Color.white));
            Wire(input, "cutTrail", AddHelperLine(input.transform, "CutTrail", spriteMaterial, 0.09f, new Color(1f, 1f, 1f, 0.9f)));

            UIManager ui = BuildUI();

            GameManager game = AddChild<GameManager>(systems, "GameManager");
            Wire(game, "levelManager", levelManager);
            Wire(game, "enemyAI", enemy);
            Wire(game, "input", input);
            Wire(game, "ui", ui);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild();
        }

        private static T AddChild<T>(Transform parent, string name) where T : Component
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private static LineRenderer AddHelperLine(Transform parent, string name, Material material, float width, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer line = AddLine(go, material, width);
            line.startColor = color;
            line.endColor = color;
            line.enabled = false;
            return line;
        }

        // ------------------------------------------------------------ Arayuz

        private static UIManager BuildUI()
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform));
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            eventSystem.AddComponent<InputSystemUIInputModule>();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif

            RectTransform safeArea = CreateRect("SafeArea", canvasObject.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Ust bar
            RectTransform bar = CreateRect("TopBar", safeArea, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-32f, 92f));
            AddImage(bar, UiSprite("Panel"), new Color(0.08f, 0.10f, 0.15f, 0.78f), Image.Type.Sliced, false);
            TMP_Text levelText = CreateText("LevelText", bar, "Level 1 / 8", 42f, TextAlignmentOptions.Left,
                new Vector2(0f, 0f), new Vector2(0.4f, 1f), new Vector2(34f, 0f), new Vector2(0f, 0f));
            levelText.fontStyle = FontStyles.Bold;
            CreateText("HintText", bar, "Sürükle: bağla   •   Çizginin üstünden geç: kes", 28f, TextAlignmentOptions.Right,
                new Vector2(0.4f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-124f, 0f)).color = new Color(1f, 1f, 1f, 0.8f);

            RectTransform restartRect = CreateRect("RestartButton", bar, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(88f, 72f));
            Button restart = AddButton(restartRect, BlueColor);
            RectTransform restartIcon = CreateRect("Icon", restartRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
            AddImage(restartIcon, UiSprite("Restart"), Color.white, Image.Type.Simple, false);

            TMP_Text winTitle, nextLabel, loseTitle, retryLabel;
            Button next, retry;
            GameObject winPanel = CreateResultPanel("WinPanel", canvasObject.transform, "Bölüm Tamamlandı", "Sonraki Level", BlueColor, out winTitle, out next, out nextLabel);
            GameObject losePanel = CreateResultPanel("LosePanel", canvasObject.transform, "Bölüm Başarısız", "Tekrar Dene", RedColor, out loseTitle, out retry, out retryLabel);

            UIManager ui = canvasObject.AddComponent<UIManager>();
            Wire(ui, "safeArea", safeArea);
            Wire(ui, "levelText", levelText);
            Wire(ui, "restartButton", restart);
            Wire(ui, "winPanel", winPanel);
            Wire(ui, "winTitle", winTitle);
            Wire(ui, "nextButton", next);
            Wire(ui, "nextLabel", nextLabel);
            Wire(ui, "losePanel", losePanel);
            Wire(ui, "retryButton", retry);
            return ui;
        }

        private static GameObject CreateResultPanel(string name, Transform parent, string title, string buttonLabel, Color color,
                                                    out TMP_Text titleText, out Button button, out TMP_Text label)
        {
            RectTransform overlay = CreateRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddImage(overlay, null, new Color(0f, 0f, 0f, 0.55f), Image.Type.Simple, true); // arkadaki tiklamalari keser

            RectTransform box = CreateRect("Box", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 420f));
            AddImage(box, UiSprite("Panel"), new Color(0.10f, 0.12f, 0.18f, 0.97f), Image.Type.Sliced, true);
            titleText = CreateText("Title", box, title, 64f, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(30f, 0f), new Vector2(-30f, -20f));
            titleText.fontStyle = FontStyles.Bold;

            RectTransform buttonRect = CreateRect("Button", box, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(440f, 120f));
            button = AddButton(buttonRect, color);
            label = CreateText("Label", buttonRect, buttonLabel, 46f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            label.fontStyle = FontStyles.Bold;

            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image AddImage(RectTransform rect, Sprite sprite, Color color, Image.Type type, bool raycastTarget)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = type;
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static Button AddButton(RectTransform rect, Color color)
        {
            Image image = AddImage(rect, UiSprite("Panel"), color, Image.Type.Sliced, true);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        private static TMP_Text CreateText(string name, Transform parent, string content, float size, TextAlignmentOptions alignment,
                                           Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = size;
            text.enableAutoSizing = true; // dar ekranda kucul, tasma
            text.fontSizeMin = size * 0.45f;
            text.fontSizeMax = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        // ------------------------------------------------------------ Proje ayarlari

        private static void AddSceneToBuild()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
                if (existing.path != ScenePath) scenes.Add(existing);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }

        // ------------------------------------------------------------ Yardimcilar

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException("Tower War dosyasi eksik: " + path);
            return asset;
        }

        private static T LoadOrCreate<T>(string path, System.Func<T> create) where T : Object
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            T asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Wire(Object target, string field, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            FindField(serialized, field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireArray(Object target, string field, Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = FindField(serialized, field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty FindField(SerializedObject serialized, string field)
        {
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new System.MissingFieldException(serialized.targetObject.GetType().Name, field);
            return property;
        }
    }
}
