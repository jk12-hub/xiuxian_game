using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>
/// 一键搭建 RPG 游戏场景：Tools → Setup Game Scene
/// </summary>
public class SceneSetupTool : EditorWindow
{
    [MenuItem("Tools/Setup Game Scene", false, 1)]
    public static void SetupScene()
    {
        if (EditorUtility.DisplayDialog("搭建RPG场景", "将清除当前场景并重建 RPG 版本，确定？", "确定", "取消"))
        {
            ClearScene();
            BuildScene();
        }
    }

    static void ClearScene()
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(go);
    }

    static void BuildScene()
    {
        // ── 1. 地面 ──
        var floorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Resources/Environment/Prototyping/Prefabs/FloorPrototype64x01x64.prefab");
        GameObject floor = floorPrefab != null
            ? PrefabUtility.InstantiatePrefab(floorPrefab) as GameObject
            : GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Ground";
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(3, 1, 3);
        GameObjectUtility.SetStaticEditorFlags(floor, StaticEditorFlags.NavigationStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ReflectionProbeStatic);
        if (floor.GetComponent<Collider>() == null)
        {
            var col = floor.AddComponent<MeshCollider>();
            col.sharedMesh = floor.GetComponent<MeshFilter>()?.sharedMesh;
        }

        // ── 2. 光源 ──
        var lightGO = new GameObject("Directional Light");
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.color = new Color(1f, 0.95f, 0.84f);
        light.shadows = LightShadows.Soft;
        lightGO.transform.rotation = Quaternion.Euler(50, -30, 0);

        // ── 3. 玩家（完整RPG组件）──
        GameObject player = CreatePlayer();
        player.tag = "Player";

        // ── 4. 俯视摄像机 ──
        var camGO = new GameObject("TopDownCamera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 50;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 500f;
        var tdc = camGO.AddComponent<TopDownCamera>();
        tdc.target = player.transform;
        tdc.followHeight = 14f;
        tdc.pitchAngle = 55f;
        camGO.AddComponent<AudioListener>();
        camGO.transform.position = player.transform.position + Vector3.up * 10 - Vector3.forward * 6;
        camGO.transform.rotation = Quaternion.Euler(55, 0, 0);

        // ── 5. NPC × 6 ──
        CreateNPC("NPC_敌_A", NPCFaction.Hostile,  player.transform, new Color(0.85f, 0.15f, 0.1f),  true,  true);
        CreateNPC("NPC_敌_B", NPCFaction.Hostile,  player.transform, new Color(0.9f, 0.25f, 0.15f),  true,  true);
        CreateNPC("NPC_中_修士", NPCFaction.Neutral,  player.transform, new Color(0.5f, 0.45f, 0.35f), false, true);
        CreateNPC("NPC_中_药师", NPCFaction.Neutral,  player.transform, new Color(0.55f, 0.5f, 0.4f),  false, true);
        CreateNPC("NPC_友_A", NPCFaction.Friendly, player.transform, new Color(0.15f, 0.7f, 0.2f),  false, false);
        CreateNPC("NPC_友_B", NPCFaction.Friendly, player.transform, new Color(0.2f, 0.75f, 0.25f), false, false);

        // ── 6. 资源 ──
        var spawnerGO = new GameObject("ResourceSpawner");
        var spawner = spawnerGO.AddComponent<ResourceSpawner>();
        spawner.spawnCenter = Vector3.zero;
        spawner.spawnSize = new Vector3(120, 0, 120);
        spawner.lingShiCount = 12;
        spawner.lingZhiCount = 12;
        spawner.lingShiPrefab = CreateResourcePrefab(ResourceType.LingShi, new Color(1f, 0.85f, 0.2f), "LingShi_Prefab");
        spawner.lingZhiPrefab = CreateResourcePrefab(ResourceType.LingZhi, new Color(0.2f, 0.85f, 0.3f), "LingZhi_Prefab");

        // ── 7. 管理器 ──
        var managersGO = new GameObject("Managers");
        managersGO.AddComponent<GameManager>();
        managersGO.AddComponent<DeathManager>();
        managersGO.AddComponent<SaveManager>();
        managersGO.AddComponent<QuestSystem>();
        var autoSave = managersGO.AddComponent<AutoSave>();
        autoSave.autoSaveInterval = 60f;

        // ── 8. RPG UI ──
        CreateRPGUI();

        // ── 9. 保存 & 烘焙 ──
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(scene.path))
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        BakeNavMesh();
        EditorUtility.SetDirty(player);
        AssetDatabase.SaveAssets();
        Debug.Log("✅ RPG 场景搭建完成！");

        if (EditorUtility.DisplayDialog("搭建完成",
            "RPG 修仙世界已就绪！\n\n🕹 操作：WASD 移动 | 鼠标左键 攻击 | E 采集 | F 对话\n⌨ 技能：Q 御剑术 | 1 烈火掌 | 2 寒冰阵 | 3 灵气护体\n📋 任务：F5 存档 | 左上 HP/MP | 底部技能栏 | 右侧任务\n\n立即测试？", "开始测试", "稍后"))
        {
            EditorApplication.EnterPlaymode();
        }
    }

    // ═══ 玩家 ═══
    static GameObject CreatePlayer()
    {
        var p = new GameObject("Player");
        var agent = p.AddComponent<NavMeshAgent>();
        agent.speed = 5f; agent.angularSpeed = 720f; agent.acceleration = 20f;
        agent.stoppingDistance = 0.3f; agent.height = 1.2f; agent.radius = 0.3f;
        agent.baseOffset = 0f;

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body"; body.transform.SetParent(p.transform);
        body.transform.localPosition = new Vector3(0, 0.6f, 0);
        body.transform.localScale = new Vector3(0.45f, 0.7f, 0.45f);
        Object.DestroyImmediate(body.GetComponent<Collider>());

        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Head"; head.transform.SetParent(p.transform);
        head.transform.localPosition = new Vector3(0, 1.1f, 0);
        head.transform.localScale = new Vector3(0.22f, 0.2f, 0.22f);
        Object.DestroyImmediate(head.GetComponent<Collider>());

        // RPG 组件
        p.AddComponent<PlayerMovement>();
        p.AddComponent<PlayerCombat>();
        p.AddComponent<PlayerHealth>();
        p.AddComponent<PlayerInventory>();
        p.AddComponent<CollectibleItem>();
        p.AddComponent<PlayerStats>();
        p.AddComponent<SkillSystem>();
        p.AddComponent<EquipmentSystem>();

        ApplyMaterial(body, new Color(0.3f, 0.6f, 1f));
        ApplyMaterial(head, new Color(0.95f, 0.85f, 0.7f));
        p.transform.position = new Vector3(0, 0.6f, 0);
        return p;
    }

    // ═══ NPC ═══
    static void CreateNPC(string name, NPCFaction faction, Transform playerTransform,
        Color bodyColor, bool hasDialogue, bool isShop)
    {
        var npc = new GameObject(name);
        Vector3 pos;
        do { pos = new Vector3(Random.Range(-45f, 45f), 0.6f, Random.Range(-45f, 45f)); }
        while (Vector3.Distance(pos, playerTransform.position) < 12f);
        npc.transform.position = pos;

        var agent = npc.AddComponent<NavMeshAgent>();
        agent.speed = 3f; agent.angularSpeed = 120f; agent.acceleration = 8f;
        agent.stoppingDistance = 1.2f; agent.height = 1.2f; agent.radius = 0.3f;

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body"; body.transform.SetParent(npc.transform);
        body.transform.localPosition = new Vector3(0, 0.6f, 0);
        body.transform.localScale = new Vector3(0.45f, 0.7f, 0.45f);
        Object.DestroyImmediate(body.GetComponent<Collider>());

        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Head"; head.transform.SetParent(npc.transform);
        head.transform.localPosition = new Vector3(0, 1.1f, 0);
        head.transform.localScale = new Vector3(0.22f, 0.2f, 0.22f);
        Object.DestroyImmediate(head.GetComponent<Collider>());

        npc.AddComponent<CapsuleCollider>().height = 1.2f;
        npc.GetComponent<CapsuleCollider>().radius = 0.3f;
        npc.GetComponent<CapsuleCollider>().center = new Vector3(0, 0.6f, 0);
        var rb = npc.AddComponent<Rigidbody>(); rb.isKinematic = true;

        var ctrl = npc.AddComponent<NPCController>();
        ctrl.faction = faction;
        ctrl.wanderRadius = 40f; ctrl.sightRange = 15f; ctrl.attackRange = 2f; ctrl.attackDamage = 1f;

        var health = npc.AddComponent<NPCHealth>();
        health.maxHealth = faction == NPCFaction.Hostile ? 7 : 5;
        health.destroyDelay = 2f;

        npc.tag = "Enemy";

        // 对话组件（中立/友军可对话）
        if (hasDialogue)
        {
            var dialogue = npc.AddComponent<NPCDialogue>();
            dialogue.npcName = name;
            dialogue.isShopNPC = isShop;
            dialogue.dialogues = new System.Collections.Generic.List<DialogueLine>
            {
                new DialogueLine
                {
                    speakerName = name,
                    text = faction == NPCFaction.Friendly
                        ? "道友小心！附近有敌对修士出没。需要帮忙吗？"
                        : "路过的修士啊... 我这里有些消息，要听听吗？",
                    choices = new System.Collections.Generic.List<DialogueChoice>
                    {
                        new DialogueChoice { text = "有什么任务可以接？", questId = faction == NPCFaction.Friendly ? "kill_hostile_3" : "collect_stone_5" },
                        new DialogueChoice { text = "只是路过，告辞", nextDialogueId = "" },
                    }
                }
            };
            // 对话触发区域
            var trigger = npc.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 4f;
            trigger.center = new Vector3(0, 0.6f, 0);
        }

        ApplyMaterial(body, bodyColor);
        ApplyMaterial(head, new Color(0.85f, 0.75f, 0.65f));
    }

    // ═══ 资源预置体 ═══
    static GameObject CreateResourcePrefab(ResourceType type, Color color, string prefabName)
    {
        string path = $"Assets/Prefabs/{prefabName}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");

        var obj = new GameObject(prefabName);
        var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "Visual"; visual.transform.SetParent(obj.transform);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        DestroyImmediate(visual.GetComponent<Collider>());
        ApplyMaterial(visual, color);

        var col = obj.AddComponent<SphereCollider>();
        col.isTrigger = true; col.radius = 1.5f;

        var node = obj.AddComponent<ResourceNode>();
        node.resourceType = type; node.amount = 1; node.respawnTime = 30f; node.activeVisual = visual;
        var flarePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Effects/ParticleSystems/Prefabs/FlareMobile.prefab");
        node.collectEffect = flarePrefab;
        obj.tag = "Resource";

        var prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
        DestroyImmediate(obj);
        return prefab;
    }

    // ═══ RPG UI ═══
    static void CreateRPGUI()
    {
        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGO.AddComponent<GraphicRaycaster>();

        var eventGO = new GameObject("EventSystem");
        eventGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        // ── 左上：RPG状态面板 (HP/MP/EXP/Level + 资源) ──
        var statusPanel = CreatePanel("StatusPanel", canvasGO.transform,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(15, -10), new Vector2(260, 175), new Color(0, 0, 0, 0.55f));

        var lvText = CreateUIText("LvText", statusPanel.transform, "Lv.1",
            new Vector2(8, -5), new Vector2(80, 22), TextAnchor.MiddleLeft, 16, Color.yellow);
        var rankText = CreateUIText("RankText", statusPanel.transform, "凡人",
            new Vector2(70, -5), new Vector2(100, 22), TextAnchor.MiddleLeft, 14, new Color(0.7f, 0.9f, 1f));

        // HP条
        CreateUIText("HPLabel", statusPanel.transform, "HP",
            new Vector2(8, -28), new Vector2(30, 18), TextAnchor.MiddleLeft, 12, Color.red);
        var hpSlider = CreateSlider("HPSlider", statusPanel.transform,
            new Vector2(40, -30), new Vector2(150, 14), new Color(0.85f, 0.15f, 0.15f));
        var hpText = CreateUIText("HPText", statusPanel.transform, "100/100",
            new Vector2(195, -28), new Vector2(60, 18), TextAnchor.MiddleRight, 11, Color.white);

        // MP条
        CreateUIText("MPLabel", statusPanel.transform, "MP",
            new Vector2(8, -48), new Vector2(30, 18), TextAnchor.MiddleLeft, 12, Color.blue);
        var mpSlider = CreateSlider("MPSlider", statusPanel.transform,
            new Vector2(40, -50), new Vector2(150, 14), new Color(0.15f, 0.4f, 0.9f));
        var mpText = CreateUIText("MPText", statusPanel.transform, "50/50",
            new Vector2(195, -48), new Vector2(60, 18), TextAnchor.MiddleRight, 11, Color.white);

        // EXP条
        var xpSlider = CreateSlider("XPSlider", statusPanel.transform,
            new Vector2(8, -68), new Vector2(244, 8), new Color(0.6f, 0.3f, 0.9f));

        // 灵石/灵植
        var lsText = CreateUIText("LingShiText", statusPanel.transform, "灵石: 0",
            new Vector2(8, -85), new Vector2(120, 24), TextAnchor.MiddleLeft, 14, new Color(1f, 0.85f, 0.2f));
        var lzText = CreateUIText("LingZhiText", statusPanel.transform, "灵植: 0",
            new Vector2(135, -85), new Vector2(120, 24), TextAnchor.MiddleLeft, 14, new Color(0.2f, 0.9f, 0.3f));

        // ── 底部：技能栏 ──
        var skillBar = CreatePanel("SkillBar", canvasGO.transform,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(0, 15), new Vector2(280, 55), new Color(0, 0, 0, 0.5f));

        CreateSkillSlot("Slot_Q", skillBar.transform, new Vector2(-110, 0), "Q");
        CreateSkillSlot("Slot_1", skillBar.transform, new Vector2(-55, 0), "1");
        CreateSkillSlot("Slot_2", skillBar.transform, new Vector2(0, 0), "2");
        CreateSkillSlot("Slot_3", skillBar.transform, new Vector2(55, 0), "3");

        // ── 对话面板（屏幕下方，默认隐藏）──
        var dialoguePanel = CreatePanel("DialoguePanel", canvasGO.transform,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(0, 80), new Vector2(500, 130), new Color(0.05f, 0.05f, 0.1f, 0.92f));
        dialoguePanel.SetActive(false);

        var speakerText = CreateUIText("SpeakerName", dialoguePanel.transform, "修士",
            new Vector2(10, -5), new Vector2(200, 24), TextAnchor.MiddleLeft, 16, Color.yellow);
        var dialogueText = CreateUIText("DialogueText", dialoguePanel.transform, "...",
            new Vector2(10, -35), new Vector2(480, 50), TextAnchor.UpperLeft, 14, Color.white);

        var choicesGO = new GameObject("Choices");
        choicesGO.transform.SetParent(dialoguePanel.transform);
        var choicesRect = choicesGO.AddComponent<RectTransform>();
        choicesRect.anchorMin = new Vector2(0, 0); choicesRect.anchorMax = new Vector2(1, 0);
        choicesRect.pivot = new Vector2(0.5f, 0);
        choicesRect.anchoredPosition = new Vector2(0, 10);
        choicesRect.sizeDelta = new Vector2(0, 35);

        // 选项按钮模板
        var choiceBtnPrefab = new GameObject("ChoiceButton");
        var btnRect = choiceBtnPrefab.AddComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(200, 28);
        var btnImg = choiceBtnPrefab.AddComponent<Image>();
        btnImg.color = new Color(0.3f, 0.3f, 0.4f, 0.9f);
        var btn = choiceBtnPrefab.AddComponent<Button>();
        var btnTxt = CreateUIText("Text", choiceBtnPrefab.transform, "选项",
            new Vector2(0, 0), new Vector2(200, 28), TextAnchor.MiddleCenter, 13, Color.white);
        choiceBtnPrefab.SetActive(false); // 模板隐藏

        // ── 右侧：任务追踪 ──
        var questPanel = CreatePanel("QuestTracker", canvasGO.transform,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
            new Vector2(-15, -140), new Vector2(220, 100), new Color(0, 0, 0, 0.45f));

        var questTitle = CreateUIText("QuestTitle", questPanel.transform, "任务",
            new Vector2(5, -5), new Vector2(210, 20), TextAnchor.MiddleLeft, 14, Color.yellow);
        var questListGO = new GameObject("QuestList");
        questListGO.transform.SetParent(questPanel.transform);
        var qlRect = questListGO.AddComponent<RectTransform>();
        qlRect.anchorMin = new Vector2(0, 0); qlRect.anchorMax = new Vector2(1, 1);
        qlRect.offsetMin = new Vector2(5, 5); qlRect.offsetMax = new Vector2(-5, -25);

        var questItemPrefab = new GameObject("QuestItem");
        var qiRect = questItemPrefab.AddComponent<RectTransform>();
        qiRect.sizeDelta = new Vector2(200, 18);
        var qiText = questItemPrefab.AddComponent<Text>();
        qiText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        qiText.fontSize = 12; qiText.color = Color.white;
        questItemPrefab.SetActive(false);

        // ── 交互提示 ──
        var promptGO = new GameObject("InteractionPrompt");
        promptGO.transform.SetParent(canvasGO.transform);
        var promptRect = promptGO.AddComponent<RectTransform>();
        promptRect.anchorMin = new Vector2(0.5f, 0.5f); promptRect.anchorMax = new Vector2(0.5f, 0.5f);
        promptRect.pivot = new Vector2(0.5f, 0.5f);
        promptRect.anchoredPosition = new Vector2(0, -40);
        promptRect.sizeDelta = new Vector2(350, 35);
        var promptText = promptGO.AddComponent<Text>();
        promptText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        promptText.alignment = TextAnchor.MiddleCenter; promptText.fontSize = 18; promptText.color = Color.white;
        var outline = promptGO.AddComponent<Outline>();
        outline.effectColor = Color.black; outline.effectDistance = new Vector2(2, 2);

        // ── 挂载 UI 脚本 ──
        var statusUI = canvasGO.AddComponent<RPGStatusUI>();
        statusUI.hpSlider = hpSlider; statusUI.hpText = hpText.GetComponent<Text>();
        statusUI.mpSlider = mpSlider; statusUI.mpText = mpText.GetComponent<Text>();
        statusUI.levelText = lvText.GetComponent<Text>();
        statusUI.rankText = rankText.GetComponent<Text>();
        statusUI.xpSlider = xpSlider;
        statusUI.lingShiText = lsText.GetComponent<Text>();
        statusUI.lingZhiText = lzText.GetComponent<Text>();

        var invUI = canvasGO.AddComponent<InventoryUI>();
        invUI.lingShiText = null;
        invUI.lingZhiText = null;

        var hpUI = canvasGO.AddComponent<HealthBarUI>();
        hpUI.healthSlider = hpSlider; hpUI.healthText = hpText.GetComponent<Text>();

        var promptUI = canvasGO.AddComponent<InteractionPromptUI>();
        promptUI.promptText = promptText; promptUI.checkRange = 3f;

        var dialogueUI = canvasGO.AddComponent<DialogueUI>();
        dialogueUI.dialoguePanel = dialoguePanel;
        dialogueUI.speakerNameText = speakerText.GetComponent<Text>();
        dialogueUI.dialogueText = dialogueText.GetComponent<Text>();
        dialogueUI.choicesContainer = choicesGO.transform;
        dialogueUI.choiceButtonPrefab = choiceBtnPrefab;

        var questUI = canvasGO.AddComponent<QuestTrackerUI>();
        questUI.questTrackerPanel = questPanel;
        questUI.questListContainer = questListGO.transform;
        questUI.questItemPrefab = questItemPrefab;

        var skillUI = canvasGO.AddComponent<SkillBarUI>();
        // 技能槽引用：按名称查找
        foreach (var slot in skillUI.skillSlots)
        {
            if (slot.icon == null) continue; // Editor中手动绑定
        }
    }

    // ═══ UI 工具 ═══
    static GameObject CreatePanel(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos; rect.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    static Slider CreateSlider(string name, Transform parent,
        Vector2 anchoredPos, Vector2 size, Color fillColor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = anchoredPos; rect.sizeDelta = size;

        // 背景
        var bg = new GameObject("Background"); bg.transform.SetParent(go.transform);
        var bgRect = bg.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero; bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero; bgRect.offsetMax = Vector2.zero;
        bg.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 0.8f);

        // 填充
        var fill = new GameObject("Fill"); fill.transform.SetParent(go.transform);
        var fillRect = fill.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
        fill.AddComponent<Image>().color = fillColor;

        var slider = go.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.targetGraphic = fill.GetComponent<Image>();
        slider.minValue = 0; slider.maxValue = 100; slider.value = 100;
        return slider;
    }

    static void CreateSkillSlot(string name, Transform parent, Vector2 anchoredPos, string hotkey)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f); rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos; rect.sizeDelta = new Vector2(48, 48);

        var bg = go.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.2f, 0.25f, 0.9f);

        // 冷却遮罩
        var overlay = new GameObject("Cooldown");
        overlay.transform.SetParent(go.transform);
        var oRect = overlay.AddComponent<RectTransform>();
        oRect.anchorMin = Vector2.zero; oRect.anchorMax = Vector2.one;
        oRect.offsetMin = Vector2.zero; oRect.offsetMax = Vector2.zero;
        var oImg = overlay.AddComponent<Image>();
        oImg.color = new Color(0, 0, 0, 0.6f); oImg.fillMethod = Image.FillMethod.Radial360;
        oImg.fillOrigin = 2; oImg.fillAmount = 0;
        oImg.raycastTarget = false;

        // 热键文字
        var hkText = new GameObject("HotkeyText");
        hkText.transform.SetParent(go.transform);
        var hkRect = hkText.AddComponent<RectTransform>();
        hkRect.anchorMin = new Vector2(0.5f, 0); hkRect.anchorMax = new Vector2(0.5f, 0);
        hkRect.pivot = new Vector2(0.5f, 0);
        hkRect.anchoredPosition = new Vector2(0, 2); hkRect.sizeDelta = new Vector2(48, 16);
        var hkT = hkText.AddComponent<Text>();
        hkT.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hkT.text = hotkey; hkT.alignment = TextAnchor.MiddleCenter;
        hkT.fontSize = 12; hkT.color = Color.white;

        // CD文字
        var cdText = new GameObject("CDText");
        cdText.transform.SetParent(go.transform);
        var cdRect = cdText.AddComponent<RectTransform>();
        cdRect.anchorMin = Vector2.zero; cdRect.anchorMax = Vector2.one;
        cdRect.offsetMin = Vector2.zero; cdRect.offsetMax = Vector2.zero;
        var cdT = cdText.AddComponent<Text>();
        cdT.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        cdT.text = ""; cdT.alignment = TextAnchor.MiddleCenter;
        cdT.fontSize = 14; cdT.color = Color.white; cdT.raycastTarget = false;
    }

    static GameObject CreateUIText(string name, Transform parent,
        string text, Vector2 anchoredPos, Vector2 size,
        TextAnchor alignment, int fontSize, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = anchoredPos; rect.sizeDelta = size;
        var txt = go.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = text; txt.alignment = alignment; txt.fontSize = fontSize; txt.color = color;
        return go;
    }

    static void ApplyMaterial(GameObject obj, Color color)
    {
        var renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
        {
            var mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            renderer.sharedMaterial = mat;
        }
    }

    static void BakeNavMesh()
    {
        try { UnityEditor.AI.NavMeshBuilder.BuildNavMesh(); Debug.Log("✅ NavMesh 烘焙成功"); }
        catch (System.Exception e) { Debug.LogWarning($"NavMesh 烘焙失败，请手动：Window → AI → Navigation → Bake\n{e.Message}"); }
    }
}
