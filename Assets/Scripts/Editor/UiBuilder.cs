using System.Collections.Generic;
using Donjon.Core.Levels;
using Donjon.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Donjon.Editor
{
    /// <summary>
    /// Construit les hiérarchies d'interface par code et affecte les références sérialisées.
    /// C'est ce qui remplace le montage à la souris dans l'inspecteur, et qui le rend reproductible :
    /// relancer le générateur redonne exactement la même interface.
    /// </summary>
    public static class UiBuilder
    {
        private const int TitleSize = 36;
        private const int BodySize = 22;

        public static void BuildSessionScreen()
        {
            GameObject canvas = EnsureCanvas("SessionCanvas");
            EnsureEventSystem();

            GameObject panel = EnsurePanel(canvas.transform, "SessionPanel", new Vector2(700f, 520f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            layout.spacing = 12f;

            CreateLabel(panel.transform, "Title", "DONJON", TitleSize);

            GameObject rowsRoot = CreateChild(panel.transform, "Rows");
            EnsureVerticalLayout(rowsRoot).spacing = 6f;

            SessionPlayerRow[] rows = new SessionPlayerRow[4];

            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = BuildSessionPlayerRow(rowsRoot.transform, i + 1);
            }

            TMP_Text countLabel = CreateLabel(panel.transform, "Count", "1/4", BodySize);
            Button addButton = CreateButton(panel.transform, "AddPlayer", "+ Ajouter un joueur");
            Button playButton = CreateButton(panel.transform, "Play", "Jouer");

            SessionScreen screen = EnsureComponent<SessionScreen>(panel);
            SetArray(screen, "_rows", rows);
            SetReference(screen, "_addPlayerButton", addButton);
            SetReference(screen, "_playButton", playButton);
            SetReference(screen, "_countLabel", countLabel);
        }

        public static void BuildHubUi()
        {
            GameObject canvas = EnsureCanvas("HubCanvas");
            EnsureEventSystem();

            BuildWalletHud(canvas.transform);
            BuildLevelSelection(canvas.transform);
            BuildShop(canvas.transform);
        }

        private static void BuildWalletHud(Transform parent)
        {
            GameObject banner = EnsurePanel(parent, "WalletHud", new Vector2(520f, 60f));
            RectTransform rect = banner.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -20f);

            HorizontalLayoutGroup layout = EnsureComponent<HorizontalLayoutGroup>(banner);
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;

            TMP_Text balance = CreateLabel(banner.transform, "Balance", "Cagnotte : 0", BodySize);
            TMP_Text players = CreateLabel(banner.transform, "Players", "1 joueur", BodySize);

            WalletHud hud = EnsureComponent<WalletHud>(banner);
            SetReference(hud, "_balanceLabel", balance);
            SetReference(hud, "_playersLabel", players);
        }

        private static void BuildLevelSelection(Transform parent)
        {
            GameObject panel = EnsurePanel(parent, "LevelSelectionPanel", new Vector2(900f, 380f));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0f, -40f);

            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            layout.spacing = 12f;

            GameObject cardsRoot = CreateChild(panel.transform, "Cards");
            HorizontalLayoutGroup cardsLayout = EnsureComponent<HorizontalLayoutGroup>(cardsRoot);
            cardsLayout.spacing = 16f;
            cardsLayout.childForceExpandWidth = true;
            cardsLayout.childControlWidth = true;

            LevelOfferCard[] cards =
            {
                BuildOfferCard(cardsRoot.transform, Difficulty.Facile),
                BuildOfferCard(cardsRoot.transform, Difficulty.Moyen),
                BuildOfferCard(cardsRoot.transform, Difficulty.Difficile)
            };

            TMP_Text status = CreateLabel(panel.transform, "Status", "À toi de choisir le niveau.", BodySize);

            LevelSelectionPanel selection = EnsureComponent<LevelSelectionPanel>(panel);
            SetArray(selection, "_cards", cards);
            SetReference(selection, "_statusLabel", status);
        }

        private static void BuildShop(Transform parent)
        {
            GameObject panel = EnsurePanel(parent, "ShopPanel", new Vector2(640f, 480f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            layout.spacing = 10f;

            CreateLabel(panel.transform, "Title", "AMÉLIORATIONS", TitleSize);
            TMP_Text balance = CreateLabel(panel.transform, "Balance", "Cagnotte : 0", BodySize);

            GameObject rowsRoot = CreateChild(panel.transform, "Rows");
            EnsureVerticalLayout(rowsRoot).spacing = 6f;

            UpgradeTrackRow template = BuildUpgradeRow(rowsRoot.transform);

            TMP_Text message = CreateLabel(panel.transform, "Message", string.Empty, BodySize);
            Button close = CreateButton(panel.transform, "Close", "Fermer");

            ShopPanel shop = EnsureComponent<ShopPanel>(panel);
            SetReference(shop, "_rowTemplate", template);
            SetReference(shop, "_rowsRoot", rowsRoot.transform);
            SetReference(shop, "_balanceLabel", balance);
            SetReference(shop, "_messageLabel", message);
            SetReference(shop, "_closeButton", close);

            // Le shop s'ouvre depuis le point de vente, pas à l'arrivée dans le hub.
            panel.SetActive(false);
        }

        private static SessionPlayerRow BuildSessionPlayerRow(Transform parent, int index)
        {
            GameObject row = CreateChild(parent, $"PlayerRow{index}");
            HorizontalLayoutGroup layout = EnsureComponent<HorizontalLayoutGroup>(row);
            layout.spacing = 12f;
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;

            TMP_Text name = CreateLabel(row.transform, "Name", $"Joueur {index}", BodySize);
            TMP_Dropdown dropdown = CreateDropdown(row.transform, "Weapon");
            Button remove = CreateButton(row.transform, "Remove", "Retirer");

            SessionPlayerRow component = EnsureComponent<SessionPlayerRow>(row);
            SetReference(component, "_nameLabel", name);
            SetReference(component, "_weaponDropdown", dropdown);
            SetReference(component, "_removeButton", remove);

            return component;
        }

        private static LevelOfferCard BuildOfferCard(Transform parent, Difficulty difficulty)
        {
            GameObject card = CreateChild(parent, $"Card{difficulty}");
            EnsureImage(card, new Color(0f, 0f, 0f, 0.25f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(card);
            layout.spacing = 6f;

            TMP_Text pool = CreateLabel(card.transform, "Pool", difficulty.ToString().ToUpperInvariant(), BodySize);
            TMP_Text name = CreateLabel(card.transform, "Name", "—", BodySize);
            TMP_Text reward = CreateLabel(card.transform, "Reward", $"Gain : {LevelReward.ForDifficulty(difficulty)}", BodySize);
            Button launch = CreateButton(card.transform, "Launch", "Lancer");

            LevelOfferCard component = EnsureComponent<LevelOfferCard>(card);
            SetEnum(component, "_difficulty", (int)difficulty);
            SetReference(component, "_difficultyLabel", pool);
            SetReference(component, "_nameLabel", name);
            SetReference(component, "_rewardLabel", reward);
            SetReference(component, "_launchButton", launch);

            return component;
        }

        private static UpgradeTrackRow BuildUpgradeRow(Transform parent)
        {
            GameObject row = CreateChild(parent, "UpgradeRowTemplate");
            HorizontalLayoutGroup layout = EnsureComponent<HorizontalLayoutGroup>(row);
            layout.spacing = 10f;
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;

            TMP_Text name = CreateLabel(row.transform, "Name", "PISTE", BodySize);
            TMP_Text tiers = CreateLabel(row.transform, "Tiers", "● ○ ○", BodySize);
            TMP_Text effect = CreateLabel(row.transform, "Effect", "—", BodySize);
            TMP_Text price = CreateLabel(row.transform, "Price", "0", BodySize);
            Button buy = CreateButton(row.transform, "Buy", "Acheter");

            UpgradeTrackRow component = EnsureComponent<UpgradeTrackRow>(row);
            SetReference(component, "_nameLabel", name);
            SetReference(component, "_tiersLabel", tiers);
            SetReference(component, "_effectLabel", effect);
            SetReference(component, "_priceLabel", price);
            SetReference(component, "_buyButton", buy);

            row.SetActive(false);
            return component;
        }

        private static GameObject EnsureCanvas(string name)
        {
            GameObject existing = GameObject.Find(name);

            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(name, typeof(RectTransform));
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        private static GameObject EnsurePanel(Transform parent, string name, Vector2 size)
        {
            GameObject panel = FindChild(parent, name) ?? CreateChild(parent, name);
            EnsureImage(panel, new Color(0f, 0f, 0f, 0.6f));

            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;

            return panel;
        }

        private static GameObject CreateChild(Transform parent, string name)
        {
            GameObject existing = FindChild(parent, name);

            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject FindChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            return child == null ? null : child.gameObject;
        }

        private static TMP_Text CreateLabel(Transform parent, string name, string text, int size)
        {
            GameObject go = CreateChild(parent, name);
            TextMeshProUGUI label = EnsureComponent<TextMeshProUGUI>(go);
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        private static Button CreateButton(Transform parent, string name, string label)
        {
            GameObject go = CreateChild(parent, name);
            EnsureImage(go, new Color(1f, 1f, 1f, 0.2f));
            Button button = EnsureComponent<Button>(go);
            CreateLabel(go.transform, "Label", label, BodySize);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 44f);
            return button;
        }

        private static TMP_Dropdown CreateDropdown(Transform parent, string name)
        {
            GameObject go = CreateChild(parent, name);
            EnsureImage(go, new Color(1f, 1f, 1f, 0.2f));
            TMP_Dropdown dropdown = EnsureComponent<TMP_Dropdown>(go);

            TMP_Text label = CreateLabel(go.transform, "Label", "Epee", BodySize);
            dropdown.captionText = label;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 44f);

            return dropdown;
        }

        private static Image EnsureImage(GameObject go, Color color)
        {
            Image image = EnsureComponent<Image>(go);
            image.color = color;
            return image;
        }

        private static VerticalLayoutGroup EnsureVerticalLayout(GameObject go)
        {
            VerticalLayoutGroup layout = EnsureComponent<VerticalLayoutGroup>(go);
            layout.childForceExpandHeight = false;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.padding = new RectOffset(16, 16, 16, 16);
            return layout;
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void SetReference(Object target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"UiBuilder : champ {fieldName} introuvable sur {target.GetType().Name}.");
                return;
            }

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum(Object target, string fieldName, int value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"UiBuilder : champ {fieldName} introuvable sur {target.GetType().Name}.");
                return;
            }

            property.enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string fieldName, IReadOnlyList<Object> values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"UiBuilder : champ {fieldName} introuvable sur {target.GetType().Name}.");
                return;
            }

            property.arraySize = values.Count;

            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
