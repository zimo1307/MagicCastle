using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MagicCastle.EditorTools
{
    /// <summary>
    /// 一键生成城堡测试场景。菜单：MagicCastle → 生成城堡场景
    /// 用彩色方块代替美术素材，以后可以把 SpriteRenderer 的图片换成真正的像素画。
    /// </summary>
    public static class CastleSceneBuilder
    {
        const string ArtDir = "Assets/Art";
        const string SpritePath = "Assets/Art/Square.png";
        const string SceneDir = "Assets/Scenes";
        const string ScenePath = "Assets/Scenes/Castle.unity";

        static Sprite square;
        static Material unlitMat;

        [MenuItem("MagicCastle/生成城堡场景")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("重新生成场景？",
                    "Castle.unity 已经存在，重新生成会覆盖它（你在场景里手动做的修改会丢失）。", "覆盖", "取消"))
                return;
            Build();
        }

        /// <summary>给命令行（batchmode）调用的入口</summary>
        public static void BuildFromCommandLine() => Build();

        static void Build()
        {
            square = EnsureSquareSprite();
            // 如果项目用的是 URP 2D，使用不受光照影响的材质，这样不放灯光也能看清
            unlitMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- 管理器 ----------
            var managers = new GameObject("GameManagers");
            managers.AddComponent<QuestManager>();
            managers.AddComponent<AffectionManager>();
            managers.AddComponent<DialogueSystem>();
            managers.AddComponent<GameUI>();

            // ---------- 城堡大厅 ----------
            var castle = new GameObject("Castle").transform;
            Block("Floor", castle, new Vector2(0, 0), new Vector2(24, 14), new Color(0.32f, 0.29f, 0.38f), -10, false);
            Block("Carpet", castle, new Vector2(0, 0), new Vector2(3, 14), new Color(0.55f, 0.12f, 0.18f), -9, false);
            Block("Wall_Top", castle, new Vector2(0, 7.5f), new Vector2(26, 1), new Color(0.18f, 0.15f, 0.24f), 0, true);
            Block("Wall_Bottom", castle, new Vector2(0, -7.5f), new Vector2(26, 1), new Color(0.18f, 0.15f, 0.24f), 0, true);
            Block("Wall_Left", castle, new Vector2(-12.5f, 0), new Vector2(1, 16), new Color(0.18f, 0.15f, 0.24f), 0, true);
            Block("Wall_Right", castle, new Vector2(12.5f, 0), new Vector2(1, 16), new Color(0.18f, 0.15f, 0.24f), 0, true);
            foreach (var p in new[] { new Vector2(-5, 3), new Vector2(5, 3), new Vector2(-5, -3), new Vector2(5, -3) })
                Block("Pillar", castle, p, new Vector2(1, 1), new Color(0.6f, 0.58f, 0.66f), 1, true);
            // 图书馆角落
            Block("Bookshelf", castle, new Vector2(-9, 6.2f), new Vector2(5, 1.2f), new Color(0.42f, 0.26f, 0.14f), 1, true);
            Block("Bookshelf", castle, new Vector2(-11.3f, 3.5f), new Vector2(1.2f, 4), new Color(0.42f, 0.26f, 0.14f), 1, true);
            // 厨房角落
            Block("KitchenTable", castle, new Vector2(9, 5.6f), new Vector2(4, 1.2f), new Color(0.7f, 0.5f, 0.3f), 1, true);
            Block("Cauldron", castle, new Vector2(11, 3), new Vector2(1.2f, 1.2f), new Color(0.15f, 0.15f, 0.15f), 1, true);
            // 王座
            Block("Throne", castle, new Vector2(0, 6.2f), new Vector2(1.6f, 1.2f), new Color(0.85f, 0.7f, 0.2f), 1, true);

            // ---------- 玩家 ----------
            var player = Block("Player", null, new Vector2(0, -5), new Vector2(0.8f, 0.8f), new Color(0.35f, 0.65f, 1f), 10, false);
            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            player.AddComponent<CircleCollider2D>().radius = 0.45f;
            player.AddComponent<PlayerController>();

            // ---------- NPC：图书管理员艾拉 ----------
            var ella = MakeNpc("NPC_Ella", new Vector2(-8, 3.5f), new Color(0.7f, 0.45f, 0.95f));
            ella.npcId = "ella";
            ella.displayName = "图书管理员 艾拉";
            ella.strangerLines = new[] { "你好，新来的学徒。我是城堡图书馆的管理员艾拉。", "书架上的魔法书会咬人，别乱碰哦。" };
            ella.friendLines = new[] { "是你呀！今天想听听星辰魔法的故事吗？", "多亏有你，图书馆的灯一直亮着。" };
            ella.quest = new QuestData
            {
                id = "crystals", title = "图书馆的魔法水晶",
                description = "为艾拉收集 3 颗魔法水晶，给图书馆的魔法灯补充魔力。",
                itemId = "crystal", itemName = "魔法水晶", requiredCount = 3, rewardAffection = 25,
            };
            ella.questOfferLines = new[] { "图书馆的魔法灯快要熄灭了……", "城堡大厅里散落着几颗魔法水晶，你能帮我找来 3 颗吗？" };
            ella.questInProgressLines = new[] { "水晶找到了吗？它们会发出淡蓝色的光。" };
            ella.questCompleteLines = new[] { "太好了，是魔法水晶！", "灯又亮起来了。谢谢你，这份人情我会记住的。" };

            // ---------- NPC：厨师波波 ----------
            var bobo = MakeNpc("NPC_Bobo", new Vector2(8, 3.5f), new Color(1f, 0.6f, 0.25f));
            bobo.npcId = "bobo";
            bobo.displayName = "厨师 波波";
            bobo.strangerLines = new[] { "哟！我是城堡厨师波波。", "饿了就来厨房，不过别偷吃我的南瓜派。" };
            bobo.friendLines = new[] { "老朋友！我给你留了一块南瓜派。", "今天的汤加了月光草，尝尝？" };
            bobo.quest = new QuestData
            {
                id = "spoon", title = "失踪的魔法汤勺",
                description = "帮波波找回他会自己搅汤的魔法汤勺。",
                itemId = "spoon", itemName = "魔法汤勺", requiredCount = 1, rewardAffection = 20,
            };
            bobo.questOfferLines = new[] { "糟了糟了！我的魔法汤勺不见了！", "没有它，汤就不会自己搅拌……你能帮我找找吗？" };
            bobo.questInProgressLines = new[] { "汤勺还没找到吗？我记得最后是在大厅南边用过它……" };
            bobo.questCompleteLines = new[] { "就是它！我的宝贝汤勺！", "作为谢礼，以后厨房随你进出！" };

            // ---------- 任务物品 ----------
            var crystalColor = new Color(0.4f, 0.95f, 1f);
            MakeItem("Crystal", new Vector2(-10, -5.5f), crystalColor, "crystal", "魔法水晶", new Vector2(0.45f, 0.45f));
            MakeItem("Crystal", new Vector2(10.5f, -5.5f), crystalColor, "crystal", "魔法水晶", new Vector2(0.45f, 0.45f));
            MakeItem("Crystal", new Vector2(0, 2), crystalColor, "crystal", "魔法水晶", new Vector2(0.45f, 0.45f));
            MakeItem("Spoon", new Vector2(-6.5f, -6), new Color(1f, 0.9f, 0.3f), "spoon", "魔法汤勺", new Vector2(0.25f, 0.7f));

            // ---------- 摄像机 ----------
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.05f, 0.1f);
            camGo.transform.position = new Vector3(0, -5, -10);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraFollow>().target = player.transform;

            // ---------- 保存 ----------
            EnsureFolder(SceneDir);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[MagicCastle] 城堡场景已生成：" + ScenePath);
        }

        static GameObject Block(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int order, bool solid)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingOrder = order;
            if (unlitMat != null) sr.sharedMaterial = unlitMat;
            if (solid) go.AddComponent<BoxCollider2D>();
            return go;
        }

        static NPC MakeNpc(string name, Vector2 pos, Color color)
        {
            var go = Block(name, null, pos, new Vector2(0.9f, 0.9f), color, 9, true);
            return go.AddComponent<NPC>();
        }

        static void MakeItem(string name, Vector2 pos, Color color, string itemId, string itemName, Vector2 size)
        {
            var go = Block(name, null, pos, size, color, 5, false);
            go.transform.rotation = Quaternion.Euler(0, 0, 45);
            go.AddComponent<BoxCollider2D>().isTrigger = true;
            var c = go.AddComponent<Collectible>();
            c.itemId = itemId;
            c.itemName = itemName;
        }

        static Sprite EnsureSquareSprite()
        {
            if (!File.Exists(SpritePath))
            {
                EnsureFolder(ArtDir);
                var tex = new Texture2D(16, 16);
                var pixels = new Color[16 * 16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SpritePath);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            if (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 16)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16;   // 16 像素 = 1 格
                importer.filterMode = FilterMode.Point; // 像素风，不模糊
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
