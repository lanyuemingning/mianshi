using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SixSquare.Editor
{
    public static class RunnerPanelBuilder
    {
        const string PrefabPath = "Assets/Resources/RunnerPanel.prefab";
        const string Art = "Assets/Art/RunnerUI/";
        static readonly Color Ink = new Color32(7, 18, 30, 255);
        static readonly Color Surface = new Color32(15, 36, 54, 255);
        static readonly Color Paper = new Color32(236, 249, 253, 255);
        static readonly Color Muted = new Color32(161, 197, 212, 255);
        static readonly Color Mint = new Color32(90, 245, 207, 255);
        static readonly Color Blue = new Color32(111, 201, 255, 255);
        static readonly Color Coral = new Color32(255, 150, 128, 255);
        static readonly Color Scrim = new Color32(4, 12, 21, 207);

        [MenuItem("SixSquare/Generate Runner UI Prefab")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) &&
                !EditorUtility.DisplayDialog("生成跑酷界面", "重新生成会覆盖 RunnerPanel 预制体中的手动布局改动。", "重新生成", "取消"))
                return;
            Generate();
        }

        public static void Generate()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(Art + "NotoSansSC-Regular.otf");
            if (!font) throw new InvalidOperationException("Missing Runner UI font.");
            var hero = LoadSprite("track-hero");
            var buttonSkin = LoadSprite("button", new Vector4(16, 16, 16, 16));
            var doubleJump = LoadSprite("double-jump");
            var glide = LoadSprite("glide");
            var longJump = LoadSprite("long-jump");

            var root = new GameObject("RunnerPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(RunnerPanel));
            try
            {
                Stretch((RectTransform)root.transform);
                var serial = new SerializedObject(root.GetComponent<RunnerPanel>());
                var main = View(root.transform, "MainView", Ink);
                var heroImage = Image(main, "TrackArtwork", hero, Color.white);
                Stretch((RectTransform)heroImage.transform);
                var aspect = heroImage.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                aspect.aspectRatio = hero.rect.width / hero.rect.height;
                Stretch((RectTransform)Image(main, "ContrastScrim", null, new Color32(4, 12, 23, 100)).transform);
                var intro = Box(main, "Intro", -259, 9, 440, 350);
                Skin(intro, buttonSkin, new Color32(7, 19, 32, 224));
                Bar(intro, "TitleRule", -134, 133, 100, 4, Mint);
                Label(intro, font, "Title", "变色跑酷", -4, 55, 360, 102, 62, Paper, TextAnchor.MiddleLeft, true);
                Label(intro, font, "EnglishTitle", "COLOR SHIFT RUN", -4, -4, 360, 32, 21, Mint, TextAnchor.MiddleLeft, true);
                var start = Action(intro, font, buttonSkin, "StartButton", "开始游戏   ›", -55, -98, 258, 62, Mint, Ink);

                var mode = View(root.transform, "ModeView", new Color32(6, 18, 31, 246));
                Label(mode, font, "ModeHeading", "选择游戏模式", 0, 240, 700, 76, 46, Paper, bold: true);
                var endlessMode = Card(mode, font, buttonSkin, doubleJump, "EndlessModeButton", "无尽模式", "程序生成 · 挑战最远距离", -170, Mint, out var endlessMark);
                var campaignMode = Card(mode, font, buttonSkin, longJump, "CampaignModeButton", "关卡模式", "Level 1 与 Level 2 循环", 170, Coral, out var campaignMark);
                var modeInfo = Label(mode, font, "ModeInfo", "", 0, -137, 860, 48, 20, Muted);
                var modeBack = Action(mode, font, buttonSkin, "ModeBackButton", "返回", -150, -240, 220, 56, Surface, Paper);
                var modeContinue = Action(mode, font, buttonSkin, "ModeContinueButton", "选择角色   ›", 150, -240, 290, 56, Mint, Ink);
                var modeMarkers = new[] { endlessMark, campaignMark };

                var selection = View(root.transform, "SelectionView", new Color32(6, 18, 31, 246));
                Label(selection, font, "Heading", "选择跑者", 0, 269, 550, 76, 46, Paper, bold: true);
                var standard = Card(selection, font, buttonSkin, doubleJump, "StandardButton", "标准跑者", "二段跳", -312, Mint, out var standardMark);
                var glideButton = Card(selection, font, buttonSkin, glide, "GlideButton", "滑翔跑者", "减缓下落", 0, Blue, out var glideMark);
                var longJumpButton = Card(selection, font, buttonSkin, longJump, "LongJumpButton", "大跳跑者", "按住空格蓄力，松开跃出", 312, Coral, out var longJumpMark);
                var info = Label(selection, font, "SelectedAbility", "", 0, -141, 910, 92, 23, Paper);
                var selectionBack = Action(selection, font, buttonSkin, "BackButton", "返回主菜单", -155, -243, 230, 56, Surface, Paper);
                var confirm = Action(selection, font, buttonSkin, "ConfirmCharacterButton", "开始奔跑   ›", 145, -243, 310, 56, Mint, Ink);

                var pause = View(root.transform, "PauseView", Scrim);
                var pauseCard = Box(pause, "PauseCard", 0, 0, 470, 372);
                Skin(pauseCard, buttonSkin, Ink);
                Bar(pauseCard, "Accent", 0, 152, 74, 4, Mint);
                Label(pauseCard, font, "PauseTitle", "已暂停", 0, 89, 400, 76, 48, Paper, bold: true);
                var resume = Action(pauseCard, font, buttonSkin, "ResumeButton", "继续奔跑", 0, 0, 320, 58, Mint, Ink);
                var pauseMenu = Action(pauseCard, font, buttonSkin, "PauseReturnButton", "结束本局", 0, -75, 320, 54, Surface, Paper);
                Label(pauseCard, font, "PauseShortcut", "ESC  继续游戏", 0, -141, 400, 32, 17, Muted);

                var result = View(root.transform, "ResultView", Scrim);
                var left = Box(result, "RunResult", -251, 33, 470, 464);
                Skin(left, buttonSkin, Ink);
                var resultTitle = Label(left, font, "ResultTitle", "本局结束", 0, 166, 408, 76, 44, Paper, bold: true);
                var distance = Label(left, font, "ResultDistance", "", 0, 76, 414, 80, 52, Mint, bold: true);
                Bar(left, "Divider", 0, 18, 370, 2, Surface);
                Label(left, font, "DistanceLabel", "本局奔跑距离", 0, -7, 410, 30, 18, Muted);
                var input = NameInput(left, font, buttonSkin);
                var submit = Action(left, font, buttonSkin, "SubmitScoreButton", "提交成绩", 0, -145, 370, 55, Mint, Ink);
                Label(left, font, "OptionalScore", "可跳过提交，直接返回主菜单", 0, -197, 400, 34, 17, Muted);
                var right = Box(result, "LeaderboardCard", 251, 33, 470, 464);
                Skin(right, buttonSkin, Ink);
                Label(right, font, "LeaderboardTitle", "本地排行榜", 0, 164, 370, 58, 34, Paper, TextAnchor.MiddleLeft, true);
                Bar(right, "RankingRule", 0, 123, 370, 2, Mint);
                var ranking = Rankings(right, font);
                var retry = Action(result, font, buttonSkin, "RetryButton", "同角色重试", -251, -239, 470, 57, Mint, Ink);
                var resultMenu = Action(result, font, buttonSkin, "ResultMenuButton", "返回主菜单", 251, -239, 470, 57, Surface, Paper);

                var hud = View(root.transform, "Hud");
                var modePlate = Box(hud, "ModePlate", 122, -62, 188, 68);
                modePlate.anchorMin = modePlate.anchorMax = new Vector2(0f, 1f);
                Skin(modePlate, buttonSkin, new Color32(7, 19, 32, 227));
                Bar(modePlate, "ModeRule", -82, 0, 4, 38, Mint);
                Label(modePlate, font, "ModeLabel", "当前模式", 8, 18, 150, 24, 14, Muted, TextAnchor.MiddleLeft);
                var modeHud = Label(modePlate, font, "ModeHudText", "无尽模式", 8, -11, 152, 40, 22, Paper, TextAnchor.MiddleLeft, true);
                modeHud.verticalOverflow = VerticalWrapMode.Overflow;

                var readout = Box(hud, "DistancePlate", -176, -62, 192, 68);
                readout.anchorMin = readout.anchorMax = Vector2.one;
                Skin(readout, buttonSkin, new Color32(7, 19, 32, 227));
                Label(readout, font, "DistanceLabel", "已奔跑距离", 0, 18, 166, 24, 15, Muted);
                var hudDistance = Label(readout, font, "DistanceText", "0.0 m", 0, -11, 176, 42, 24, Mint, bold: true);
                hudDistance.verticalOverflow = VerticalWrapMode.Overflow;
                var pauseButton = Action(hud, font, buttonSkin, "PauseButton", "Ⅱ", -48, -62, 49, 56, Ink, Paper);
                var pauseRect = (RectTransform)pauseButton.transform;
                pauseRect.anchorMin = pauseRect.anchorMax = Vector2.one;

                Set(serial, "mainView", main.gameObject);
                Set(serial, "modeView", mode.gameObject);
                Set(serial, "selectionView", selection.gameObject);
                Set(serial, "endlessModeButton", endlessMode);
                Set(serial, "campaignModeButton", campaignMode);
                Set(serial, "modeContinueButton", modeContinue);
                Set(serial, "modeBackButton", modeBack);
                Set(serial, "modeInfoText", modeInfo);
                var modeMarks = serial.FindProperty("modeMarkers");
                modeMarks.arraySize = 2;
                modeMarks.GetArrayElementAtIndex(0).objectReferenceValue = modeMarkers[0];
                modeMarks.GetArrayElementAtIndex(1).objectReferenceValue = modeMarkers[1];
                Set(serial, "pauseView", pause.gameObject);
                Set(serial, "resultView", result.gameObject);
                Set(serial, "hudView", hud.gameObject);
                Set(serial, "resultTitleText", resultTitle);
                Set(serial, "distanceText", hudDistance);
                Set(serial, "modeHudText", modeHud);
                Set(serial, "characterInfoText", info);
                Set(serial, "resultDistanceText", distance);
                Set(serial, "rankingText", ranking);
                Set(serial, "playerNameInput", input);
                Set(serial, "startButton", start);
                Set(serial, "standardButton", standard);
                Set(serial, "glideButton", glideButton);
                Set(serial, "longJumpButton", longJumpButton);
                Set(serial, "confirmCharacterButton", confirm);
                Set(serial, "selectionBackButton", selectionBack);
                Set(serial, "pauseButton", pauseButton);
                Set(serial, "resumeButton", resume);
                Set(serial, "pauseReturnButton", pauseMenu);
                Set(serial, "retryButton", retry);
                Set(serial, "submitScoreButton", submit);
                Set(serial, "returnMenuButton", resultMenu);
                serial.FindProperty("distanceFormat").stringValue = "{0:0.0} m";
                serial.FindProperty("resultDistanceFormat").stringValue = "{0:0.0} m";
                var marks = serial.FindProperty("selectionMarkers");
                marks.arraySize = 3;
                marks.GetArrayElementAtIndex(0).objectReferenceValue = standardMark;
                marks.GetArrayElementAtIndex(1).objectReferenceValue = glideMark;
                marks.GetArrayElementAtIndex(2).objectReferenceValue = longJumpMark;
                serial.ApplyModifiedPropertiesWithoutUndo();

                foreach (var view in new[] { mode, selection, pause, result, hud }) view.gameObject.SetActive(false);
                int uiLayer = LayerMask.NameToLayer("UI");
                foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = uiLayer;
                if (!PrefabUtility.SaveAsPrefabAsset(root, PrefabPath)) throw new InvalidOperationException("Could not save RunnerPanel.");
                AssetDatabase.SaveAssets();
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static Sprite LoadSprite(string name, Vector4 border = default)
        {
            var path = Art + name + ".png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Missing UI sprite at " + path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = name != "track-hero";
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void Set(SerializedObject obj, string name, UnityEngine.Object value) => obj.FindProperty(name).objectReferenceValue = value;

        static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static RectTransform View(Transform parent, string name, Color? color = null)
        {
            var rect = Box(parent, name, 0, 0, 0, 0);
            Stretch(rect);
            if (color.HasValue) Skin(rect, null, color.Value).raycastTarget = true;
            return rect;
        }

        static Image Skin(RectTransform rect, Sprite sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sprite && sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        static Image Image(Transform parent, string name, Sprite sprite, Color color, float x = 0, float y = 0, float w = 0, float h = 0)
            => Skin(Box(parent, name, x, y, w, h), sprite, color);

        static void Bar(Transform parent, string name, float x, float y, float w, float h, Color color)
            => Image(parent, name, null, color, x, y, w, h);

        static Text Label(Transform parent, Font font, string name, string text, float x, float y, float w, float h,
            int size, Color color, TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = false)
        {
            var label = Box(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = alignment;
            label.color = color;
            label.supportRichText = false;
            label.raycastTarget = false;
            return label;
        }

        static Button Clickable(RectTransform rect, Sprite skin, Color background)
        {
            var image = Skin(rect, skin, background);
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color32(205, 233, 255, 255);
            colors.selectedColor = new Color32(205, 233, 255, 255);
            colors.pressedColor = new Color32(145, 179, 209, 255);
            colors.disabledColor = new Color32(123, 142, 155, 175);
            button.colors = colors;
            return button;
        }

        static Button Action(Transform parent, Font font, Sprite skin, string name, string title,
            float x, float y, float w, float h, Color background, Color foreground)
        {
            var rect = Box(parent, name, x, y, w, h);
            var button = Clickable(rect, skin, background);
            Label(rect, font, "Label", title, 0, 0, w - 12, h, 22, foreground, bold: true);
            return button;
        }

        static Button Card(Transform parent, Font font, Sprite skin, Sprite icon, string name, string title, string ability,
            float x, Color accent, out GameObject marker)
        {
            var rect = Box(parent, name, x, 66, 286, 286);
            var button = Clickable(rect, skin, Surface);
            Image(rect, "AbilityIcon", icon, Color.white, 0, 34, 145, 145).preserveAspect = true;
            Label(rect, font, "RunnerName", title, 0, -59, 265, 53, 30, Paper, bold: true);
            Label(rect, font, "AbilityName", ability, 0, -102, 264, 31, 20, accent);
            marker = Image(rect, "SelectedHighlight", null, accent, 0, 131, 109, 4).gameObject;
            marker.SetActive(false);
            return button;
        }

        static InputField NameInput(Transform parent, Font font, Sprite skin)
        {
            var rect = Box(parent, "PlayerNameInput", 0, -73, 370, 54);
            var image = Skin(rect, skin, Surface);
            image.raycastTarget = true;
            var input = rect.gameObject.AddComponent<InputField>();
            input.targetGraphic = image;
            input.textComponent = Label(rect, font, "Name", "", 0, 0, 336, 50, 22, Paper, TextAnchor.MiddleLeft);
            input.placeholder = Label(rect, font, "Placeholder", "输入玩家名字", 0, 0, 336, 50, 20, Muted, TextAnchor.MiddleLeft);
            input.customCaretColor = true;
            input.caretColor = Mint;
            input.characterLimit = 24;
            return input;
        }

        static Text Rankings(Transform parent, Font font)
        {
            var viewport = Box(parent, "RankingViewport", 0, -38, 374, 291);
            Skin(viewport, null, new Color32(0, 0, 0, 0)).raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var ranking = Label(viewport, font, "RankingText", "", 0, 0, 0, 0, 24, Paper, TextAnchor.UpperLeft);
            var rect = ranking.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = Vector2.zero;
            ranking.lineSpacing = 1.25f;
            ranking.verticalOverflow = VerticalWrapMode.Overflow;
            ranking.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = rect;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28;
            return ranking;
        }
    }
}
