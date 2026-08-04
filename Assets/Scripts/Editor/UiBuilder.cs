using Donjon.Core.Levels;
using Donjon.UI;
using TMPro;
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
            EditorSerialization.SetArray(screen, "_rows", rows);
            EditorSerialization.SetReference(screen, "_addPlayerButton", addButton);
            EditorSerialization.SetReference(screen, "_playButton", playButton);
            EditorSerialization.SetReference(screen, "_countLabel", countLabel);
        }

        /// <summary>
        /// Monte l'interface du hub et rend ses points d'intérêt : chacun a besoin du panneau qu'il
        /// ouvre et de l'invite qu'il affiche. Seule la cagnotte reste affichée en permanence,
        /// parce qu'elle informe sans rien demander.
        /// </summary>
        public static HubUi BuildHubUi()
        {
            GameObject canvas = EnsureCanvas("HubCanvas");
            EnsureEventSystem();

            BuildWalletHud(canvas.transform);

            GameObject shopPrompt = BuildPrompt(canvas.transform, "ShopPrompt", "E — Améliorations");
            ShopPanel shop = BuildShop(canvas.transform);

            GameObject armoryPrompt = BuildPrompt(canvas.transform, "ArmoryPrompt", "E — Armurerie");
            ArmoryPanel armory = BuildArmory(canvas.transform);

            GameObject boardPrompt = BuildPrompt(canvas.transform, "QuestBoardPrompt", "E — Tableau de quêtes");
            LevelSelectionPanel board = BuildLevelSelection(canvas.transform);

            return new HubUi(
                new HubStation(shop, shopPrompt),
                new HubStation(armory, armoryPrompt),
                new HubStation(board, boardPrompt));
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
            EditorSerialization.SetReference(hud, "_balanceLabel", balance);
            EditorSerialization.SetReference(hud, "_playersLabel", players);
        }

        private static LevelSelectionPanel BuildLevelSelection(Transform parent)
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
            Button close = CreateButton(panel.transform, "Close", "Fermer");

            LevelSelectionPanel selection = EnsureComponent<LevelSelectionPanel>(panel);
            EditorSerialization.SetArray(selection, "_cards", cards);
            EditorSerialization.SetReference(selection, "_statusLabel", status);
            EditorSerialization.SetReference(selection, "_closeButton", close);

            // Le tableau s'ouvre depuis le hub, pas à l'arrivée : sans ça les cartes resteraient
            // affichées sous le curseur verrouillé de la vue à la première personne, donc hors d'atteinte.
            panel.SetActive(false);
            return selection;
        }

        /// <summary>
        /// L'invite affichée au contact d'un point d'intérêt. Masquée au montage : c'est le point
        /// d'intérêt qui l'affiche quand le joueur entre dans sa zone, et la retire quand il s'éloigne.
        /// </summary>
        private static GameObject BuildPrompt(Transform parent, string name, string text)
        {
            GameObject prompt = EnsurePanel(parent, name, new Vector2(420f, 56f));
            RectTransform rect = prompt.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f);

            EnsureVerticalLayout(prompt);
            CreateLabel(prompt.transform, "Label", text, BodySize);

            prompt.SetActive(false);
            return prompt;
        }

        private static ShopPanel BuildShop(Transform parent)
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
            EditorSerialization.SetReference(shop, "_rowTemplate", template);
            EditorSerialization.SetReference(shop, "_rowsRoot", rowsRoot.transform);
            EditorSerialization.SetReference(shop, "_balanceLabel", balance);
            EditorSerialization.SetReference(shop, "_messageLabel", message);
            EditorSerialization.SetReference(shop, "_closeButton", close);

            // Le shop s'ouvre depuis le point de vente, pas à l'arrivée dans le hub.
            panel.SetActive(false);
            return shop;
        }

        /// <summary>
        /// Monte l'armurerie sur le même moule que le shop : un gabarit de ligne cloné une fois par
        /// arme du catalogue. Aucune arme n'est nommée ici, sans quoi en ajouter une au catalogue
        /// demanderait de repasser par le montage de l'interface.
        /// </summary>
        private static ArmoryPanel BuildArmory(Transform parent)
        {
            GameObject panel = EnsurePanel(parent, "ArmoryPanel", new Vector2(720f, 420f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            layout.spacing = 10f;

            CreateLabel(panel.transform, "Title", "ARMURERIE", TitleSize);

            GameObject rowsRoot = CreateChild(panel.transform, "Rows");
            EnsureVerticalLayout(rowsRoot).spacing = 6f;

            WeaponChoiceRow template = BuildWeaponRow(rowsRoot.transform);

            TMP_Text message = CreateLabel(panel.transform, "Message", string.Empty, BodySize);
            Button close = CreateButton(panel.transform, "Close", "Fermer");

            ArmoryPanel armory = EnsureComponent<ArmoryPanel>(panel);
            EditorSerialization.SetReference(armory, "_rowTemplate", template);
            EditorSerialization.SetReference(armory, "_rowsRoot", rowsRoot.transform);
            EditorSerialization.SetReference(armory, "_messageLabel", message);
            EditorSerialization.SetReference(armory, "_closeButton", close);

            // L'armurerie s'ouvre depuis le râtelier, pas à l'arrivée dans le hub.
            panel.SetActive(false);
            return armory;
        }

        private static WeaponChoiceRow BuildWeaponRow(Transform parent)
        {
            GameObject row = CreateChild(parent, "WeaponRowTemplate");
            HorizontalLayoutGroup layout = EnsureComponent<HorizontalLayoutGroup>(row);
            layout.spacing = 10f;
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;

            TMP_Text name = CreateLabel(row.transform, "Name", "ARME", BodySize);
            TMP_Text stats = CreateLabel(row.transform, "Stats", "—", BodySize);
            TMP_Text state = CreateLabel(row.transform, "State", string.Empty, BodySize);
            Button equip = CreateButton(row.transform, "Equip", "Équiper");

            WeaponChoiceRow component = EnsureComponent<WeaponChoiceRow>(row);
            EditorSerialization.SetReference(component, "_nameLabel", name);
            EditorSerialization.SetReference(component, "_statsLabel", stats);
            EditorSerialization.SetReference(component, "_stateLabel", state);
            EditorSerialization.SetReference(component, "_equipButton", equip);

            row.SetActive(false);
            return component;
        }

        private static SessionPlayerRow BuildSessionPlayerRow(Transform parent, int index)
        {
            GameObject row = CreateChild(parent, $"PlayerRow{index}");
            HorizontalLayoutGroup layout = EnsureComponent<HorizontalLayoutGroup>(row);
            layout.spacing = 12f;
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;

            // Le choix d'arme a quitté cet écran pour l'armurerie du hub : le bouton qu'un montage
            // antérieur a laissé doit disparaître, sinon il resterait cliquable sans rien faire.
            DestroyChild(row.transform, "Weapon");

            TMP_Text name = CreateLabel(row.transform, "Name", $"Joueur {index}", BodySize);
            TMP_Text weaponLabel = CreateLabel(row.transform, "WeaponLabel", "Arme : Epee", BodySize);
            Button remove = CreateButton(row.transform, "Remove", "Retirer");

            SessionPlayerRow component = EnsureComponent<SessionPlayerRow>(row);
            EditorSerialization.SetReference(component, "_nameLabel", name);
            EditorSerialization.SetReference(component, "_weaponLabel", weaponLabel);
            EditorSerialization.SetReference(component, "_removeButton", remove);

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
            EditorSerialization.SetEnum(component, "_difficulty", (int)difficulty);
            EditorSerialization.SetReference(component, "_difficultyLabel", pool);
            EditorSerialization.SetReference(component, "_nameLabel", name);
            EditorSerialization.SetReference(component, "_rewardLabel", reward);
            EditorSerialization.SetReference(component, "_launchButton", launch);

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
            EditorSerialization.SetReference(component, "_nameLabel", name);
            EditorSerialization.SetReference(component, "_tiersLabel", tiers);
            EditorSerialization.SetReference(component, "_effectLabel", effect);
            EditorSerialization.SetReference(component, "_priceLabel", price);
            EditorSerialization.SetReference(component, "_buyButton", buy);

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

        /// <summary>
        /// Crée un enfant, ou reprend celui qui porte déjà ce nom. Dans les deux cas il passe en
        /// dernier : l'ordre d'affichage suit ainsi l'ordre de construction, y compris sur une
        /// hiérarchie déjà montée dont on a réarrangé les éléments.
        /// </summary>
        private static GameObject CreateChild(Transform parent, string name)
        {
            GameObject go = FindChild(parent, name);

            if (go == null)
            {
                go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(parent, false);
            }

            go.transform.SetAsLastSibling();
            return go;
        }

        /// <summary>Retire un enfant laissé par un montage antérieur et devenu sans objet.</summary>
        private static void DestroyChild(Transform parent, string name)
        {
            GameObject existing = FindChild(parent, name);

            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }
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
    }
}
