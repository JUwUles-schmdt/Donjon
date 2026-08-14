using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Core.Save;
using Donjon.Core.Session;
using Donjon.Gameplay.Levels.Alien;
using Donjon.Gameplay.Levels.Chess;
using Donjon.Gameplay.Levels.Colosseum;
using Donjon.Gameplay.Levels.Convoy;
using Donjon.Gameplay.Player;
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

        private static readonly Vector2 s_buttonSize = new Vector2(180f, 44f);
        private static readonly Vector2 s_fieldSize = new Vector2(260f, 44f);

        /// <summary>
        /// Monte le menu principal. Il ne connaît ni la session ni le réseau : il n'a qu'à ouvrir
        /// l'écran suivant ou fermer le jeu.
        /// </summary>
        public static void BuildMainMenu(string sessionSceneName)
        {
            GameObject canvas = EnsureCanvas("MainMenuCanvas");
            EnsureEventSystem();

            // Un voile plein écran, sous le panneau. Sans lui le menu est une boîte qui flotte sur
            // la couleur d'effacement de la caméra ; avec lui, c'est un écran.
            GameObject backdrop = CreateChild(canvas.transform, "Backdrop");
            EnsureImage(backdrop, UiTheme.Voile);
            Stretch(backdrop.GetComponent<RectTransform>());

            GameObject panel = EnsurePanel(canvas.transform, "MainMenuPanel", new Vector2(620f, 420f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            MakeSelfSizing(panel);
            layout.spacing = UiTheme.EcartSerre;
            layout.padding = new RectOffset(UiTheme.Marge, UiTheme.Marge, UiTheme.Marge, UiTheme.Marge);
            layout.childAlignment = TextAnchor.MiddleCenter;

            CreateLabel(panel.transform, "Title", "DONJON", UiTheme.TailleTitre).color = UiTheme.Accent;
            CreateLabel(panel.transform, "Subtitle", "Coopération à quatre", UiTheme.TailleCorps).color = UiTheme.TexteDiscret;

            // Le pseudo se saisit ici, avant tout le reste : c'est la première chose qu'on voit en
            // ouvrant le jeu, et la seule qui doive être faite avant de pouvoir jouer à plusieurs.
            Heading(panel.transform, "NameCaption", "PSEUDO");
            TMP_InputField nameField = CreateInputField(panel.transform, "NameField", "ton pseudo");
            nameField.characterLimit = PlayerIdentity.MaxLength;

            TMP_Text nameHint = CreateLabel(panel.transform, "NameHint", string.Empty, UiTheme.TailleNote);
            nameHint.color = UiTheme.TexteDiscret;

            Heading(panel.transform, "SlotsCaption", "SAUVEGARDES");

            GameObject slotsRoot = CreateChild(panel.transform, "Slots");
            EnsureVerticalLayout(slotsRoot).spacing = 6f;

            SaveSlotRow[] slots = new SaveSlotRow[SaveSlots.Count];

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = BuildSaveSlotRow(slotsRoot.transform, i + 1);
            }

            // « Jouer » porte l'accent et « Quitter » non : c'est tout ce qu'il faut pour que l'œil
            // trouve le bouton qu'il cherche sans lire les deux.
            Spacer(panel.transform, "GapActions");
            Button play = CreateButton(panel.transform, "Play", "Jouer", UiTheme.Bouton.Principal);
            Button quit = CreateButton(panel.transform, "Quit", "Quitter");

            TMP_Text version = CreateLabel(panel.transform, "Version", string.Empty, UiTheme.TailleNote);
            version.color = UiTheme.TexteDiscret;

            MainMenuScreen screen = EnsureComponent<MainMenuScreen>(panel);
            EditorSerialization.SetReference(screen, "_playButton", play);
            EditorSerialization.SetReference(screen, "_quitButton", quit);
            EditorSerialization.SetReference(screen, "_versionLabel", version);
            EditorSerialization.SetReference(screen, "_nameField", nameField);
            EditorSerialization.SetReference(screen, "_nameHint", nameHint);
            EditorSerialization.SetArray(screen, "_slotRows", slots);
            EditorSerialization.SetString(screen, "_sessionSceneName", sessionSceneName);
        }

        /// <summary>
        /// Une ligne d'emplacement : ce qu'il contient, un bouton pour l'ouvrir, un pour l'effacer.
        /// Le bouton d'effacement est plus étroit que l'autre — c'est le geste qu'on veut faire par
        /// choix et non par inadvertance en visant celui d'à côté.
        /// </summary>
        private static SaveSlotRow BuildSaveSlotRow(Transform parent, int slot)
        {
            GameObject row = CreateChild(parent, $"Slot{slot}");

            // Un fond propre à la ligne : trois emplacements alignés sans cadre se lisent comme une
            // seule masse, et l'on ne voit plus lequel de ces boutons va avec lequel.
            EnsureImage(row, UiTheme.Bloc);
            EnsureRowLayout(row, UiTheme.EcartSerre).padding = new RectOffset(12, 12, 8, 8);

            TMP_Text label = AsCell(CreateLabel(row.transform, "Label", $"Emplacement {slot}", UiTheme.TailleCorps), 1f);
            label.alignment = TextAlignmentOptions.Left;

            Button select = CreateButton(row.transform, "Select", "Reprendre");
            Button erase = CreateButton(row.transform, "Erase", "Effacer", UiTheme.Bouton.Danger);
            EnsureSize(erase.gameObject, new Vector2(120f, s_buttonSize.y));

            SaveSlotRow component = EnsureComponent<SaveSlotRow>(row);
            EditorSerialization.SetInt(component, "_slot", slot);
            EditorSerialization.SetReference(component, "_label", label);
            EditorSerialization.SetReference(component, "_selectButton", select);
            EditorSerialization.SetReference(component, "_deleteButton", erase);

            return component;
        }

        /// <summary>
        /// Monte l'écran d'ouverture : la composition de la partie, et les deux façons d'y entrer
        /// à plusieurs — l'héberger, ou la rejoindre avec son code.
        /// </summary>
        public static void BuildSessionScreen()
        {
            GameObject canvas = EnsureCanvas("SessionCanvas");
            EnsureEventSystem();

            GameObject panel = EnsurePanel(canvas.transform, "SessionPanel", new Vector2(700f, 620f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            MakeSelfSizing(panel);
            layout.spacing = 12f;

            // Composer la session à la main a laissé la place à la jonction en ligne : le bouton
            // qu'un montage antérieur a posé doit disparaître, sinon il resterait cliquable sans
            // rien faire.
            DestroyChild(panel.transform, "AddPlayer");

            CreateLabel(panel.transform, "Title", "DONJON", TitleSize);

            GameObject rowsRoot = CreateChild(panel.transform, "Rows");
            EnsureVerticalLayout(rowsRoot).spacing = 6f;

            SessionPlayerRow[] rows = new SessionPlayerRow[GameSession.MaxPlayers];

            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = BuildSessionPlayerRow(rowsRoot.transform, i + 1);
            }

            TMP_Text countLabel = CreateLabel(panel.transform, "Count", $"1/{GameSession.MaxPlayers}", BodySize);
            TMP_Text statusLabel = CreateLabel(panel.transform, "Status", string.Empty, BodySize);

            Button hostButton = CreateButton(panel.transform, "Host", "Héberger une partie");

            GameObject joinRow = CreateChild(panel.transform, "JoinRow");
            HorizontalLayoutGroup joinLayout = EnsureComponent<HorizontalLayoutGroup>(joinRow);
            joinLayout.spacing = 10f;
            joinLayout.childAlignment = TextAnchor.MiddleCenter;
            joinLayout.childControlWidth = true;
            joinLayout.childControlHeight = true;
            joinLayout.childForceExpandWidth = false;

            TMP_InputField codeField = CreateInputField(joinRow.transform, "Code", "Code de la partie");
            Button joinButton = CreateButton(joinRow.transform, "Join", "Rejoindre");

            Button playButton = CreateButton(panel.transform, "Play", "Jouer");
            Button leaveButton = CreateButton(panel.transform, "Leave", "Quitter la partie");

            SessionScreen screen = EnsureComponent<SessionScreen>(panel);
            EditorSerialization.SetArray(screen, "_rows", rows);
            EditorSerialization.SetReference(screen, "_hostButton", hostButton);
            EditorSerialization.SetReference(screen, "_joinButton", joinButton);
            EditorSerialization.SetReference(screen, "_leaveButton", leaveButton);
            EditorSerialization.SetReference(screen, "_playButton", playButton);
            EditorSerialization.SetReference(screen, "_codeField", codeField);
            EditorSerialization.SetReference(screen, "_countLabel", countLabel);
            EditorSerialization.SetReference(screen, "_statusLabel", statusLabel);

            // Il n'y a rien à quitter tant qu'on n'est dans aucune partie : l'écran le rallume
            // à la connexion.
            leaveButton.gameObject.SetActive(false);
        }

        /// <summary>
        /// Monte l'ATH du joueur : ses points de vie en bas à gauche, et le viseur au centre.
        /// Posé dans la scène et non sur l'avatar, parce qu'il montre l'état du seul joueur local
        /// et qu'un avatar par joueur en donnerait autant de copies.
        /// </summary>
        public static void BuildPlayerHud()
        {
            GameObject canvas = EnsureCanvas("PlayerHudCanvas");
            BuildVitals(canvas.transform);
            BuildCrosshair(canvas.transform);
            BuildOutcomeBanner(canvas.transform);
            BuildPauseMenu(canvas.transform);
            BuildAbilities(canvas.transform);
            BuildRoster(canvas.transform);
        }

        /// <summary>
        /// Monte le coin des pouvoirs, en bas à droite : l'anneau du tour de l'arme avec les
        /// secondes qui restent, et à sa gauche l'actif trouvé qu'on tient.
        ///
        /// En bas à droite, à l'opposé de la vie : les deux se consultent à des moments différents —
        /// on regarde sa vie quand on encaisse, ses pouvoirs quand on décide — et les mettre du même
        /// côté aurait chargé un seul coin de l'écran.
        /// </summary>
        private static void BuildAbilities(Transform parent)
        {
            GameObject root = CreateChild(parent, "Abilities");
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-40f, 40f);
            rect.sizeDelta = new Vector2(220f, 110f);

            GameObject spell = CreateChild(root.transform, "Spell");
            RectTransform spellRect = spell.GetComponent<RectTransform>();
            spellRect.anchorMin = new Vector2(1f, 0f);
            spellRect.anchorMax = new Vector2(1f, 0f);
            spellRect.pivot = new Vector2(1f, 0f);
            spellRect.anchoredPosition = Vector2.zero;
            spellRect.sizeDelta = new Vector2(104f, 104f);

            // L'anneau creux plutôt qu'un disque : le chiffre s'écrit au milieu, et une jauge qui
            // tourne autour de lui se lit sans le cacher.
            GameObject track = CreateChild(spell.transform, "Track");
            Image trackImage = EnsureImage(track, new Color(0f, 0f, 0f, 0.45f));
            trackImage.sprite = CrosshairSpriteBuilder.BuildRing();
            Stretch(track.GetComponent<RectTransform>());

            GameObject fill = CreateChild(spell.transform, "Fill");
            Image fillImage = EnsureImage(fill, new Color(0.95f, 0.9f, 0.6f, 0.95f));
            fillImage.sprite = CrosshairSpriteBuilder.BuildRing();
            Stretch(fill.GetComponent<RectTransform>());

            // Rempli en arc depuis le haut, dans le sens des aiguilles : c'est le sens que prend
            // n'importe quel compte à rebours, et il n'y a rien à apprendre pour le lire.
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Radial360;
            fillImage.fillOrigin = (int)Image.Origin360.Top;
            fillImage.fillClockwise = true;
            fillImage.fillAmount = 1f;

            TMP_Text seconds = CreateLabel(spell.transform, "Seconds", "PRÊT", 22);
            Stretch(seconds.rectTransform);
            seconds.alignment = TextAlignmentOptions.Center;

            GameObject power = CreateChild(root.transform, "Power");
            RectTransform powerRect = power.GetComponent<RectTransform>();
            powerRect.anchorMin = new Vector2(1f, 0f);
            powerRect.anchorMax = new Vector2(1f, 0f);
            powerRect.pivot = new Vector2(1f, 0f);
            powerRect.anchoredPosition = new Vector2(-116f, 14f);
            powerRect.sizeDelta = new Vector2(76f, 76f);

            EnsureImage(power, new Color(1f, 1f, 1f, 0.08f));

            GameObject powerIcon = CreateChild(power.transform, "Icon");
            Image powerImage = EnsureImage(powerIcon, Color.white);
            RectTransform powerIconRect = powerIcon.GetComponent<RectTransform>();
            Stretch(powerIconRect);
            powerIconRect.offsetMin = new Vector2(12f, 12f);
            powerIconRect.offsetMax = new Vector2(-12f, -12f);

            TMP_Text powerSeconds = CreateLabel(power.transform, "Seconds", string.Empty, 26);
            Stretch(powerSeconds.rectTransform);
            powerSeconds.alignment = TextAlignmentOptions.Center;
            powerSeconds.raycastTarget = false;

            PlayerAbilityHud hud = EnsureComponent<PlayerAbilityHud>(root);
            EditorSerialization.SetReference(hud, "_cooldownFill", fillImage);
            EditorSerialization.SetReference(hud, "_cooldownLabel", seconds);
            EditorSerialization.SetReference(hud, "_powerRoot", power);
            EditorSerialization.SetReference(hud, "_powerIcon", powerImage);
            EditorSerialization.SetReference(hud, "_powerCooldownLabel", powerSeconds);
            EditorSerialization.SetArray(hud, "_powerIcons", PowerUpIconBuilder.BuildAll());

            // Éteint au montage : il n'apparaît qu'à celui qui tient une trouvaille.
            power.SetActive(false);
        }

        /// <summary>
        /// Monte le panneau de tabulation : la composition de l'équipe, et ce que le joueur a trouvé
        /// dans les coffres.
        ///
        /// Posé sur l'ATH comme le menu de pause, et pour la même raison : on veut savoir qui est là
        /// partout où l'on joue, et un panneau par niveau aurait été cinq panneaux à corriger.
        /// </summary>
        private static void BuildRoster(Transform parent)
        {
            EnsureEventSystem();

            GameObject panel = EnsurePanel(parent, "RosterPanel", new Vector2(640f, 420f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            MakeSelfSizing(panel);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;

            CreateLabel(panel.transform, "Title", "ÉQUIPE", TitleSize);

            GameObject rowsRoot = CreateChild(panel.transform, "Rows");
            EnsureVerticalLayout(rowsRoot).spacing = 4f;

            SessionPlayerRow[] rows = new SessionPlayerRow[GameSession.MaxPlayers];

            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = BuildSessionPlayerRow(rowsRoot.transform, i + 1);
            }

            TMP_Text status = CreateLabel(panel.transform, "Status", string.Empty, 18);

            // La bulle est créée avant les cases, qui doivent la connaître, et remise au dernier rang
            // à la fin : dans un canevas, l'ordre des enfants est l'ordre de dessin, et une bulle
            // posée avant les cases passerait dessous — c'est-à-dire nulle part.
            GameObject tooltipRoot = CreateChild(panel.transform, "Tooltip");
            TooltipBubble tooltip = BuildTooltipBubble(tooltipRoot);

            GameObject powerUps = CreateChild(panel.transform, "PowerUps");
            EnsureVerticalLayout(powerUps).spacing = 6f;
            CreateLabel(powerUps.transform, "Title", "TROUVAILLES", 20);

            // Les passifs sur une rangée, les actifs sur l'autre : la première dit ce qu'on est
            // devenu, la seconde ce qu'il reste à dépenser, et les mélanger obligerait à se rappeler
            // laquelle des six cases répond à laquelle des deux questions.
            Transform passives = BuildSlotRow(powerUps.transform, "Passives").transform;
            Transform actives = BuildSlotRow(powerUps.transform, "Actives").transform;

            PowerUpSlot[] slots =
            {
                BuildPowerUpSlot(passives, PowerUpKind.Vigueur, tooltip),
                BuildPowerUpSlot(passives, PowerUpKind.Celerite, tooltip),
                BuildPowerUpSlot(passives, PowerUpKind.Tranchoir, tooltip),
                BuildPowerUpSlot(actives, PowerUpKind.Panacee, tooltip),
                BuildPowerUpSlot(actives, PowerUpKind.Souffle, tooltip),
                BuildPowerUpSlot(actives, PowerUpKind.Elan, tooltip)
            };

            CreateLabel(panel.transform, "Hint", "Tab pour refermer", 16).color = new Color(1f, 1f, 1f, 0.55f);

            tooltipRoot.transform.SetAsLastSibling();

            RosterPanel roster = EnsureComponent<RosterPanel>(panel);
            EditorSerialization.SetArray(roster, "_rows", rows);
            EditorSerialization.SetReference(roster, "_statusLabel", status);
            EditorSerialization.SetReference(roster, "_powerUpsSection", powerUps);
            EditorSerialization.SetArray(roster, "_slots", slots);

            // La touche vit sur le canevas et non sur le panneau : un panneau fermé est éteint, et
            // ne pourrait pas guetter la touche qui le rallume.
            RosterToggle toggle = EnsureComponent<RosterToggle>(parent.gameObject);
            EditorSerialization.SetReference(toggle, "_panel", roster);
            EditorSerialization.SetReference(toggle, "_rosterAction", PrefabBuilder.FindUiAction("Roster"));

            // Éteint au montage : c'est la tabulation qui l'ouvre, et une scène ouverte dans
            // l'éditeur ne doit pas s'ouvrir sur la liste des joueurs.
            panel.SetActive(false);
        }

        /// <summary>Une rangée de cases, centrée : trois passifs d'un côté, trois actifs de l'autre.</summary>
        private static GameObject BuildSlotRow(Transform parent, string name)
        {
            GameObject row = CreateChild(parent, name);
            HorizontalLayoutGroup layout = EnsureRowLayout(row, 10f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = false;
            return row;
        }

        /// <summary>
        /// Une case de trouvaille : son symbole, sa teinte, et le nombre qu'on en porte.
        ///
        /// Le symbole est un enfant de la case et non la case elle-même : c'est le fond qui reçoit
        /// le survol, et il doit rester sensible sur toute sa surface — y compris dans les coins que
        /// la figure ne remplit pas.
        /// </summary>
        private static PowerUpSlot BuildPowerUpSlot(Transform parent, PowerUpKind kind, TooltipBubble tooltip)
        {
            GameObject slot = CreateChild(parent, $"Slot{kind}");
            EnsureImage(slot, new Color(1f, 1f, 1f, 0.08f));
            EnsureSize(slot, new Vector2(76f, 76f));

            GameObject icon = CreateChild(slot.transform, "Icon");
            Image iconImage = EnsureImage(icon, Color.white);
            iconImage.sprite = PowerUpIconBuilder.Build(kind);

            // La figure ne prend pas le survol : posée par-dessus le fond, elle le lui volerait, et
            // le survol s'arrêterait au bord du dessin plutôt qu'à celui de la case.
            iconImage.raycastTarget = false;

            RectTransform iconRect = icon.GetComponent<RectTransform>();
            Stretch(iconRect);
            iconRect.offsetMin = new Vector2(12f, 12f);
            iconRect.offsetMax = new Vector2(-12f, -12f);

            TMP_Text count = CreateLabel(slot.transform, "Count", string.Empty, 17);
            count.raycastTarget = false;
            count.alignment = TextAlignmentOptions.BottomRight;
            RectTransform countRect = count.rectTransform;
            Stretch(countRect);
            countRect.offsetMin = new Vector2(0f, 2f);
            countRect.offsetMax = new Vector2(-6f, 0f);

            PowerUpSlot component = EnsureComponent<PowerUpSlot>(slot);
            EditorSerialization.SetEnum(component, "_kind", (int)kind);
            EditorSerialization.SetReference(component, "_icon", iconImage);
            EditorSerialization.SetReference(component, "_countLabel", count);
            EditorSerialization.SetReference(component, "_tooltip", tooltip);
            EditorSerialization.SetColor(component, "_carriedTint", PowerUpIconBuilder.ColorOf(kind));

            return component;
        }

        /// <summary>
        /// La bulle des infobulles. Son porteur est retiré de la disposition du panneau : posée dans
        /// la pile, elle y aurait réservé une ligne vide au milieu des cases, qui aurait grandi et
        /// rétréci au gré des survols.
        /// </summary>
        private static TooltipBubble BuildTooltipBubble(GameObject root)
        {
            EnsureComponent<LayoutElement>(root).ignoreLayout = true;

            GameObject bubble = CreateChild(root.transform, "Bubble");
            EnsureImage(bubble, new Color(0.05f, 0.05f, 0.08f, 0.95f));

            RectTransform bubbleRect = bubble.GetComponent<RectTransform>();
            bubbleRect.anchorMin = new Vector2(0.5f, 0.5f);
            bubbleRect.anchorMax = new Vector2(0.5f, 0.5f);

            // Le pivot au bas du milieu : la bulle est posée sur le haut de la case survolée, et
            // c'est vers le haut qu'elle grandit quand la phrase est longue.
            bubbleRect.pivot = new Vector2(0.5f, 0f);
            bubbleRect.sizeDelta = new Vector2(380f, 100f);

            VerticalLayoutGroup layout = EnsureComponent<VerticalLayoutGroup>(bubble);
            layout.padding = new RectOffset(14, 14, 10, 10);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            MakeSelfSizing(bubble);

            TMP_Text title = CreateLabel(bubble.transform, "Title", string.Empty, 19);
            title.alignment = TextAlignmentOptions.Left;

            TMP_Text body = CreateLabel(bubble.transform, "Body", string.Empty, 16);
            body.alignment = TextAlignmentOptions.TopLeft;

            TooltipBubble component = EnsureComponent<TooltipBubble>(root);
            EditorSerialization.SetReference(component, "_bubble", bubbleRect);
            EditorSerialization.SetReference(component, "_titleLabel", title);
            EditorSerialization.SetReference(component, "_bodyLabel", body);

            bubble.SetActive(false);
            return component;
        }

        /// <summary>
        /// Monte le menu d'échappement. Posé sur l'ATH parce qu'il est monté partout où l'on joue —
        /// le hub comme les quatre niveaux — et qu'il n'y a pas de raison d'en avoir un par thème.
        ///
        /// Il lui faut un système d'événements : c'est un menu qui se clique, et une scène de
        /// niveau n'en pose pas pour elle-même.
        /// </summary>
        private static void BuildPauseMenu(Transform parent)
        {
            EnsureEventSystem();

            GameObject panel = EnsurePanel(parent, "PausePanel", new Vector2(460f, 320f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            MakeSelfSizing(panel);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;

            CreateLabel(panel.transform, "Title", "PAUSE", TitleSize);

            Button resume = CreateButton(panel.transform, "Resume", "Reprendre");
            Button menu = CreateButton(panel.transform, "Menu", "Menu principal");
            Button quit = CreateButton(panel.transform, "Quit", "Quitter le jeu");

            PausePanel pause = EnsureComponent<PausePanel>(panel);
            EditorSerialization.SetReference(pause, "_resumeButton", resume);
            EditorSerialization.SetReference(pause, "_menuButton", menu);
            EditorSerialization.SetReference(pause, "_quitButton", quit);
            EditorSerialization.SetString(pause, "_mainMenuSceneName", SceneBuilder.MainMenuSceneName);
            EditorSerialization.SetReference(pause, "_summaryPanel", BuildSessionSummary(parent));

            // La touche vit sur le canevas et non sur le panneau : un panneau fermé est éteint, et
            // ne pourrait pas guetter la touche qui le rallume.
            PauseMenuToggle toggle = EnsureComponent<PauseMenuToggle>(parent.gameObject);
            EditorSerialization.SetReference(toggle, "_panel", pause);
            EditorSerialization.SetReference(toggle, "_cancelAction", PrefabBuilder.FindUiAction("Cancel"));

            // Éteint au montage : c'est la touche d'échappement qui l'ouvre, et une scène ouverte
            // dans l'éditeur ne doit pas s'ouvrir sur un menu de pause.
            panel.SetActive(false);

            BuildDebugPanel(parent);
        }

        /// <summary>
        /// Monte la fenêtre d'essai, ouverte par F1 : aller droit à un niveau, se donner de l'or,
        /// monter un palier.
        ///
        /// Elle est montée partout où l'on joue, comme le menu de pause et pour la même raison :
        /// le défaut qu'on cherche à reproduire n'est pas toujours dans le hub, et devoir retourner
        /// au hub pour changer de niveau est précisément ce qu'elle supprime.
        ///
        /// Ses boutons de niveau ne sont pas montés ici. Ils se déduisent du catalogue, qui
        /// n'existe qu'une fois la partie ouverte ; les écrire dans la scène y figerait la liste des
        /// niveaux du jour. Le montage ne pose que le modèle, éteint, que le panneau recopie.
        /// </summary>
        private static void BuildDebugPanel(Transform parent)
        {
            GameObject panel = EnsurePanel(parent, "DebugPanel", new Vector2(560f, 520f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            MakeSelfSizing(panel);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;

            CreateLabel(panel.transform, "Title", "ESSAI (F1)", TitleSize);

            TMP_Text status = CreateLabel(panel.transform, "Status", string.Empty, BodySize);
            status.color = UiTheme.TexteDiscret;

            Heading(panel.transform, "LevelsCaption", "NIVEAUX");

            GameObject levels = CreateChild(panel.transform, "Levels");
            EnsureVerticalLayout(levels).spacing = 4f;

            // Le modèle, éteint : le panneau le recopie une fois par niveau du catalogue. Il vit
            // sous la pile pour en hériter la largeur, et n'est jamais montré tel quel.
            Button template = CreateButton(levels.transform, "LevelTemplate", "Niveau");
            template.gameObject.SetActive(false);

            Spacer(panel.transform, "GapActions");
            Heading(panel.transform, "CheatsCaption", "PROGRESSION");

            Button gold = CreateButton(panel.transform, "Gold", "+500 or");
            Button upgrade = CreateButton(panel.transform, "Upgrade", "Monter un palier");

            Spacer(panel.transform, "GapClose");
            Button close = CreateButton(panel.transform, "Close", "Fermer");

            DebugPanel debug = EnsureComponent<DebugPanel>(panel);
            EditorSerialization.SetReference(debug, "_levelRoot", levels.transform);
            EditorSerialization.SetReference(debug, "_levelButtonTemplate", template);
            EditorSerialization.SetReference(debug, "_statusLabel", status);
            EditorSerialization.SetReference(debug, "_goldButton", gold);
            EditorSerialization.SetReference(debug, "_upgradeButton", upgrade);
            EditorSerialization.SetReference(debug, "_closeButton", close);

            // La touche vit sur le canevas : un panneau fermé est éteint et ne guetterait rien.
            DebugPanelToggle toggle = EnsureComponent<DebugPanelToggle>(parent.gameObject);
            EditorSerialization.SetReference(toggle, "_panel", debug);

            panel.SetActive(false);
        }

        /// <summary>
        /// Monte le bilan de fin de partie, montré au moment de quitter.
        ///
        /// Posé sur l'ATH à côté du menu de pause, et non dedans : le menu se referme pour le
        /// laisser paraître, et un panneau logé sous un panneau éteint s'éteindrait avec lui.
        ///
        /// Ses deux étiquettes sont vides au montage. C'est le panneau qui les écrit à chaque
        /// ouverture, à partir du relevé de la partie en cours — un texte d'exemple laissé ici se
        /// verrait tel quel le jour où ce relevé viendrait à manquer.
        /// </summary>
        private static SessionSummaryPanel BuildSessionSummary(Transform parent)
        {
            GameObject panel = EnsurePanel(parent, "SessionSummaryPanel", new Vector2(520f, 360f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            MakeSelfSizing(panel);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;

            TMP_Text headline = CreateLabel(panel.transform, "Headline", string.Empty, TitleSize);
            TMP_Text body = CreateLabel(panel.transform, "Body", string.Empty, BodySize);

            Spacer(panel.transform, "Gap");

            // Partir passe en premier et dans le ton principal : on n'arrive sur cet écran qu'en
            // ayant demandé à quitter. Rester est la marche arrière, et vient donc après.
            Button leave = CreateButton(panel.transform, "Leave", "Quitter la partie", UiTheme.Bouton.Principal);
            Button stay = CreateButton(panel.transform, "Stay", "Rester");

            SessionSummaryPanel summary = EnsureComponent<SessionSummaryPanel>(panel);
            EditorSerialization.SetReference(summary, "_headline", headline);
            EditorSerialization.SetReference(summary, "_body", body);
            EditorSerialization.SetReference(summary, "_leaveButton", leave);
            EditorSerialization.SetReference(summary, "_stayButton", stay);
            EditorSerialization.SetString(summary, "_mainMenuSceneName", SceneBuilder.MainMenuSceneName);

            // Éteint au montage : c'est le menu de pause qui l'ouvre, et lui seul.
            panel.SetActive(false);
            return summary;
        }

        /// <summary>
        /// Le bandeau d'issue, au milieu de l'écran et éteint jusqu'à la fin du niveau. Au milieu
        /// et non dans un coin : c'est le seul moment où l'on ne joue plus, et il n'y a donc rien
        /// qu'il puisse cacher.
        /// </summary>
        private static void BuildOutcomeBanner(Transform parent)
        {
            GameObject root = CreateChild(parent, "LevelOutcome");
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 120f);
            rect.sizeDelta = new Vector2(720f, 140f);

            GameObject panel = CreateChild(root.transform, "Panel");
            EnsureImage(panel, new Color(0f, 0f, 0f, 0.65f));
            Stretch(panel.GetComponent<RectTransform>());

            TMP_Text title = CreateAnchoredLabel(panel.transform, "Title", "NIVEAU RÉUSSI", 44, new Vector2(0f, -18f), new Vector2(720f, 56f));
            TMP_Text detail = CreateAnchoredLabel(panel.transform, "Detail", string.Empty, 24, new Vector2(0f, -80f), new Vector2(720f, 34f));

            LevelOutcomeHud hud = EnsureComponent<LevelOutcomeHud>(root);
            EditorSerialization.SetReference(hud, "_panel", panel);
            EditorSerialization.SetReference(hud, "_titleLabel", title);
            EditorSerialization.SetReference(hud, "_detailLabel", detail);

            // Éteint au montage : c'est la fin du niveau qui l'allume, et une scène ouverte dans
            // l'éditeur ne doit pas s'ouvrir sur un « niveau réussi » figé.
            panel.SetActive(false);
        }

        private static void BuildVitals(Transform parent)
        {
            GameObject root = CreateChild(parent, "Vitals");
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(40f, 40f);
            rect.sizeDelta = new Vector2(320f, 72f);

            GameObject track = CreateChild(root.transform, "Track");
            EnsureImage(track, new Color(0f, 0f, 0f, 0.55f));
            RectTransform trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = Vector2.zero;
            trackRect.anchorMax = Vector2.zero;
            trackRect.pivot = Vector2.zero;
            trackRect.anchoredPosition = Vector2.zero;
            trackRect.sizeDelta = new Vector2(320f, 28f);

            GameObject fill = CreateChild(track.transform, "Fill");
            Image fillImage = EnsureImage(fill, new Color(0.35f, 0.8f, 0.4f, 0.95f));
            Stretch(fill.GetComponent<RectTransform>());
            MakeHorizontalFill(fillImage);

            TMP_Text label = CreateLabel(root.transform, "Value", "100 / 100", BodySize);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.zero;
            labelRect.pivot = Vector2.zero;
            labelRect.anchoredPosition = new Vector2(0f, 34f);
            labelRect.sizeDelta = new Vector2(320f, 32f);
            label.alignment = TextAlignmentOptions.Left;

            PlayerVitalsHud hud = EnsureComponent<PlayerVitalsHud>(root);
            EditorSerialization.SetReference(hud, "_fill", fillImage);
            EditorSerialization.SetReference(hud, "_label", label);
        }

        /// <summary>
        /// Monte l'ATH de l'alien : sa vie, et sous elle son adaptation. Les deux jauges sont
        /// superposées parce qu'elles se lisent ensemble — voir la vie descendre de moins en
        /// moins vite pendant que l'adaptation monte est ce qui fait comprendre qu'il faut
        /// changer de manière de frapper.
        /// </summary>
        public static void BuildAlienHud(AdaptiveAlien alien, AlienBossPattern pattern, string displayName)
        {
            GameObject canvas = EnsureCanvas("AlienHudCanvas");

            GameObject root = CreateChild(canvas.transform, "AlienVitals");
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -24f);
            rect.sizeDelta = new Vector2(720f, 152f);

            GameObject frame = CreateChild(root.transform, "Frame");
            EnsureImage(frame, new Color(0f, 0f, 0f, 0.5f));
            Stretch(frame.GetComponent<RectTransform>());

            // L'unique jauge d'adaptation qu'un montage antérieur a posée doit disparaître : les
            // trois qui l'ont remplacée occupent la place où elle se trouvait, et laissée là, elle
            // s'affichait par-dessus elles.
            DestroyChild(frame.transform, "AdaptationTrack");
            DestroyChild(frame.transform, "AdaptationLabel");

            // Le nom vient de qui monte le bandeau : le même cadre sert à l'alien de sa chasse, au
            // gardien de l'arène et au minotaure du dédale, et « ALIEN » écrit en dur les annonçait
            // tous les trois sous le nom du premier.
            CreateAnchoredLabel(frame.transform, "Name", displayName, BodySize, new Vector2(0f, -6f), new Vector2(720f, 28f));

            Image health = CreateBar(frame.transform, "HealthTrack", new Vector2(0f, -38f), new Vector2(680f, 22f), new Color(0.85f, 0.25f, 0.3f, 0.95f));

            // Les trois adaptations sous la vie, plus fines : elles informent sur la seconde, pas
            // sur la première, et des jauges de même taille laisseraient croire à quatre barres de vie.
            Image slash = BuildAdaptationRow(frame.transform, "Slash", -70f, out TMP_Text slashLabel);
            Image pierce = BuildAdaptationRow(frame.transform, "Pierce", -94f, out TMP_Text pierceLabel);
            Image blunt = BuildAdaptationRow(frame.transform, "Blunt", -118f, out TMP_Text bluntLabel);

            // L'annonce des coups spéciaux se pose sous le cadre, hors de son fond sombre : c'est
            // le seul élément qui doit accrocher l'œil de quelqu'un qui regardait le combat.
            TMP_Text action = CreateAnchoredLabel(root.transform, "Action", string.Empty, 28, new Vector2(0f, -160f), new Vector2(720f, 34f));

            AlienVitalsHud hud = EnsureComponent<AlienVitalsHud>(root);
            EditorSerialization.SetReference(hud, "_alien", alien);
            EditorSerialization.SetReference(hud, "_pattern", pattern);
            EditorSerialization.SetReference(hud, "_frame", frame);
            EditorSerialization.SetReference(hud, "_healthFill", health);
            EditorSerialization.SetReference(hud, "_slashFill", slash);
            EditorSerialization.SetReference(hud, "_slashLabel", slashLabel);
            EditorSerialization.SetReference(hud, "_pierceFill", pierce);
            EditorSerialization.SetReference(hud, "_pierceLabel", pierceLabel);
            EditorSerialization.SetReference(hud, "_bluntFill", blunt);
            EditorSerialization.SetReference(hud, "_bluntLabel", bluntLabel);
            EditorSerialization.SetReference(hud, "_actionLabel", action);
        }

        /// <summary>
        /// Une ligne d'adaptation : son intitulé à gauche, sa jauge à droite. Les trois lignes sont
        /// bâties par le même code, sans quoi elles finiraient par ne plus s'aligner entre elles.
        /// </summary>
        private static Image BuildAdaptationRow(Transform parent, string name, float y, out TMP_Text label)
        {
            label = CreateAnchoredLabel(parent, $"{name}Label", name, 16, new Vector2(-230f, y + 3f), new Vector2(220f, 20f));
            label.alignment = TextAlignmentOptions.Left;

            return CreateBar(parent, $"{name}Track", new Vector2(115f, y), new Vector2(450f, 12f), new Color(0.45f, 0.7f, 1f, 0.95f));
        }

        /// <summary>Une jauge : un fond sombre, et par-dessus un remplissage qui se vide par la gauche.</summary>
        private static Image CreateBar(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            GameObject track = CreateChild(parent, name);
            EnsureImage(track, new Color(0f, 0f, 0f, 0.6f));

            RectTransform trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0.5f, 1f);
            trackRect.anchorMax = new Vector2(0.5f, 1f);
            trackRect.pivot = new Vector2(0.5f, 1f);
            trackRect.anchoredPosition = position;
            trackRect.sizeDelta = size;

            GameObject fill = CreateChild(track.transform, "Fill");
            Image fillImage = EnsureImage(fill, color);
            Stretch(fill.GetComponent<RectTransform>());
            MakeHorizontalFill(fillImage);

            return fillImage;
        }

        private static TMP_Text CreateAnchoredLabel(Transform parent, string name, string text, int size, Vector2 position, Vector2 bounds)
        {
            TMP_Text label = CreateLabel(parent, name, text, size);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = bounds;
            return label;
        }

        /// <summary>
        /// Monte une armurerie hors du hub, pour un niveau qui laisse choisir son arme à l'entrée.
        ///
        /// Le même panneau que celui du hub, sur son propre canevas : deux armureries dans deux
        /// scènes différentes ne se voient jamais, et les monter séparément évite au hub d'exporter
        /// la sienne à qui n'en veut qu'une copie.
        /// </summary>
        public static HubStation BuildLevelArmory()
        {
            GameObject canvas = EnsureCanvas("LevelArmoryCanvas");
            EnsureEventSystem();

            GameObject prompt = BuildPrompt(canvas.transform, "ArmoryPrompt", "E — Armurerie");
            ArmoryPanel armory = BuildArmory(canvas.transform);

            return new HubStation(armory, prompt);
        }

        /// <summary>
        /// Monte le bandeau de route du convoi : une piste en haut de l'écran, un repère qui la
        /// remonte, et le numéro de la vague en cours.
        ///
        /// En haut et sur toute la largeur : c'est une carte du trajet, et elle doit se lire à
        /// l'endroit où le regard passe déjà en cherchant ce qui arrive de face.
        /// </summary>
        public static void BuildConvoyHud(ConvoyLevelController level)
        {
            GameObject canvas = EnsureCanvas("ConvoyHudCanvas");

            GameObject root = CreateChild(canvas.transform, "ConvoyRoute");
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -28f);
            rect.sizeDelta = new Vector2(1000f, 60f);

            GameObject track = CreateChild(root.transform, "Track");
            EnsureImage(track, new Color(0f, 0f, 0f, 0.55f));

            RectTransform trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0.5f, 1f);
            trackRect.anchorMax = new Vector2(0.5f, 1f);
            trackRect.pivot = new Vector2(0f, 1f);
            trackRect.anchoredPosition = new Vector2(-500f, 0f);
            trackRect.sizeDelta = new Vector2(1000f, 16f);

            GameObject travelled = CreateChild(track.transform, "Travelled");
            Image travelledImage = EnsureImage(travelled, new Color(0.85f, 0.72f, 0.35f, 0.9f));
            Stretch(travelled.GetComponent<RectTransform>());
            MakeHorizontalFill(travelledImage);

            // Ce repère s'est appelé « Cart » comme la charrette du niveau, et le montage du décor,
            // qui cherche ses objets par leur nom dans toute la scène, a fini par prendre l'un pour
            // l'autre. Ce qu'un montage antérieur a laissé sous ce nom est donc retiré : c'est un
            // hybride, moitié repère d'interface et moitié attelage.
            DestroyChild(track.transform, "Cart");

            // Le repère est fils de la piste et ancré à sa gauche : sa position se lit alors en
            // points depuis le départ, ce qui est exactement ce que la part parcourue donne.
            GameObject marker = CreateChild(track.transform, "CartMarker");
            EnsureImage(marker, new Color(1f, 0.95f, 0.8f, 1f));

            RectTransform markerRect = marker.GetComponent<RectTransform>();
            markerRect.anchorMin = new Vector2(0f, 0.5f);
            markerRect.anchorMax = new Vector2(0f, 0.5f);
            markerRect.pivot = new Vector2(0.5f, 0.5f);
            markerRect.anchoredPosition = Vector2.zero;
            markerRect.sizeDelta = new Vector2(18f, 26f);

            // Le pourcentage, juste sous le bout de la piste et aligné à droite : c'est là que le
            // regard finit sa course en lisant la barre, et c'est le chiffre qu'on cherche quand la
            // jauge seule ne suffit plus à décider si l'on tient un dernier assaut ou si l'on pousse.
            TMP_Text percent = CreateAnchoredLabel(root.transform, "Percent", "0 %", 22, new Vector2(-40f, -20f), new Vector2(240f, 28f));
            percent.alignment = TextAlignmentOptions.Right;
            percent.color = new Color(1f, 0.95f, 0.8f, 1f);

            TMP_Text wave = CreateAnchoredLabel(root.transform, "Wave", string.Empty, 20, new Vector2(0f, -22f), new Vector2(1000f, 26f));

            TMP_Text hold = CreateAnchoredLabel(root.transform, "Held", "CONVOI BLOQUÉ", 22, new Vector2(0f, -48f), new Vector2(1000f, 28f));
            hold.color = new Color(0.95f, 0.55f, 0.3f, 1f);
            hold.gameObject.SetActive(false);

            ConvoyHud hud = EnsureComponent<ConvoyHud>(root);
            EditorSerialization.SetReference(hud, "_level", level);
            EditorSerialization.SetReference(hud, "_track", trackRect);
            EditorSerialization.SetReference(hud, "_marker", markerRect);
            EditorSerialization.SetReference(hud, "_travelled", travelledImage);
            EditorSerialization.SetReference(hud, "_percentLabel", percent);
            EditorSerialization.SetReference(hud, "_waveLabel", wave);
            EditorSerialization.SetReference(hud, "_holdLabel", hold);
        }

        /// <summary>
        /// Monte le compte des vagues de l'arène : la vague en cours sur son total, et ce qui reste
        /// debout sous elle.
        ///
        /// En haut et au milieu, là où le regard passe déjà en cherchant ce qui entre par les
        /// portes. Deux lignes plutôt qu'une : le total ne change jamais en cours de vague, alors
        /// que le compte des assaillants descend à chaque coup porté, et les mêler ferait clignoter
        /// l'un au rythme de l'autre.
        /// </summary>
        public static void BuildColosseumHud(ColosseumLevelController level)
        {
            GameObject canvas = EnsureCanvas("ColosseumHudCanvas");

            GameObject root = CreateChild(canvas.transform, "ArenaWaves");
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -24f);
            rect.sizeDelta = new Vector2(760f, 90f);

            GameObject plate = CreateChild(root.transform, "Plate");
            EnsureImage(plate, new Color(0f, 0f, 0f, 0.5f));
            Stretch(plate.GetComponent<RectTransform>());

            TMP_Text wave = CreateAnchoredLabel(plate.transform, "Wave", "VAGUE 1 / 5", 34, new Vector2(0f, -14f), new Vector2(760f, 44f));
            TMP_Text detail = CreateAnchoredLabel(plate.transform, "Detail", string.Empty, 20, new Vector2(0f, -58f), new Vector2(760f, 28f));
            detail.color = new Color(1f, 0.9f, 0.7f, 0.9f);

            ColosseumHud hud = EnsureComponent<ColosseumHud>(root);
            EditorSerialization.SetReference(hud, "_level", level);
            EditorSerialization.SetReference(hud, "_waveLabel", wave);
            EditorSerialization.SetReference(hud, "_detailLabel", detail);
        }

        /// <summary>
        /// Suspend la jauge de structure au-dessus de la charrette, comme la barre d'une pièce
        /// d'échecs au-dessus d'elle : on la lit en regardant ce qu'on défend.
        /// </summary>
        public static void BuildConvoyCartBar(ConvoyCart cart)
        {
            GameObject root = CreateChild(cart.transform, "StructureBar");

            Canvas canvas = EnsureComponent<Canvas>(root);
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(260f, 30f);

            // La charrette est un cube étiré : la hauteur est donnée en repère local, sans quoi la
            // jauge s'enfoncerait dedans ou flotterait trois mètres au-dessus.
            rect.localPosition = new Vector3(0f, 1.6f, 0f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = new Vector3(0.01f / cart.transform.localScale.x, 0.01f / cart.transform.localScale.y, 0.01f);

            GameObject track = CreateChild(root.transform, "Track");
            EnsureImage(track, new Color(0f, 0f, 0f, 0.65f));
            Stretch(track.GetComponent<RectTransform>());

            GameObject fill = CreateChild(track.transform, "Fill");
            Image fillImage = EnsureImage(fill, new Color(0.55f, 0.75f, 0.45f, 0.95f));
            Stretch(fill.GetComponent<RectTransform>());
            MakeHorizontalFill(fillImage);

            ConvoyCartHud hud = EnsureComponent<ConvoyCartHud>(root);
            EditorSerialization.SetReference(hud, "_cart", cart);
            EditorSerialization.SetReference(hud, "_fill", fillImage);
        }

        /// <summary>
        /// Monte, au-dessus d'un coffre, le panneau qui montre ce qui en sort.
        ///
        /// En espace monde et non sur l'ATH : la trouvaille appartient au coffre qui la donne, et
        /// affichée au centre de l'écran elle ne dirait pas lequel — ce qui compte quand quatre
        /// joueurs en ouvrent quatre à la fois.
        /// </summary>
        public static LootPopup BuildLootPopup(Transform chest)
        {
            GameObject root = CreateChild(chest, "LootPopup");

            Canvas canvas = EnsureComponent<Canvas>(root);
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(260f, 200f);
            rect.localPosition = new Vector3(0f, 0.9f, 0f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * 0.01f;

            CanvasGroup group = EnsureComponent<CanvasGroup>(root);

            GameObject icon = CreateChild(root.transform, "Icon");
            Image iconImage = EnsureImage(icon, Color.white);
            iconImage.raycastTarget = false;

            RectTransform iconRect = icon.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 1f);
            iconRect.anchorMax = new Vector2(0.5f, 1f);
            iconRect.pivot = new Vector2(0.5f, 1f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(130f, 130f);

            TMP_Text label = CreateAnchoredLabel(root.transform, "Name", string.Empty, 42, new Vector2(0f, -140f), new Vector2(260f, 56f));
            label.raycastTarget = false;

            LootPopup popup = EnsureComponent<LootPopup>(root);
            EditorSerialization.SetReference(popup, "_icon", iconImage);
            EditorSerialization.SetReference(popup, "_label", label);
            EditorSerialization.SetReference(popup, "_group", group);

            // Éteint : c'est l'ouverture du coffre qui l'allume, et un dédale de dix coffres ne doit
            // pas s'annoncer par dix noms de trouvailles flottant au-dessus des murs.
            root.SetActive(false);
            return popup;
        }

        /// <summary>
        /// Le cadran de la boussole, en espace monde, posé sur le support qu'on lui donne : la
        /// distance qui reste jusqu'à l'arrivée, sous l'aiguille.
        ///
        /// Sur une traversée de neuf cents unités, sous une brume qui va et vient, l'aiguille dit
        /// où aller mais pas combien il en reste — et une mer sans fin annoncée se traverse à
        /// l'aveugle.
        /// </summary>
        /// <summary>
        /// Suspend au-dessus d'une cage le panneau par lequel son prisonnier parle.
        ///
        /// Un panneau du monde et non de l'interface : ce que dit cet homme vient de lui, et le
        /// mettre en haut de l'écran l'aurait détaché de la cage où il faut aller le chercher — on
        /// aurait lu un renseignement tombé du ciel plutôt que quelqu'un qu'on vient de délivrer.
        ///
        /// Il fait face à la caméra par lui-même, comme la barre d'une pièce d'échecs : une
        /// inscription plate sur l'eau ne se lit que d'un seul bord.
        /// </summary>
        public static TMP_Text BuildPrisonerLabel(Transform cage)
        {
            GameObject root = CreateChild(cage, "Speech");

            Canvas canvas = EnsureComponent<Canvas>(root);
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(900f, 90f);
            rect.localPosition = new Vector3(0f, 1.8f, 0f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * 0.01f;

            TMP_Text label = CreateLabel(root.transform, "Value", string.Empty, 34);
            Stretch(label.rectTransform);
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.95f, 0.92f, 0.78f, 1f);

            EnsureComponent<Billboard>(root);

            label.gameObject.SetActive(false);
            return label;
        }

        public static TMP_Text BuildCompassLabel(Transform mount)
        {
            GameObject root = CreateChild(mount, "Distance");

            Canvas canvas = EnsureComponent<Canvas>(root);
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(200f, 60f);
            rect.localPosition = new Vector3(0f, 0.35f, 0f);
            rect.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rect.localScale = Vector3.one * 0.006f;

            TMP_Text label = CreateLabel(root.transform, "Value", "0 m", 40);
            Stretch(label.rectTransform);
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.95f, 0.9f, 0.75f, 1f);

            return label;
        }

        /// <summary>
        /// Suspend le pseudo au-dessus d'un avatar.
        ///
        /// Fils de l'avatar et en espace monde : l'étiquette voyage avec celui qu'elle nomme, et
        /// posée sur le canevas d'écran elle aurait été la même pour les quatre.
        /// </summary>
        public static void BuildPlayerNameplate(Transform player, float height)
        {
            GameObject root = CreateChild(player, "Nameplate");

            Canvas canvas = EnsureComponent<Canvas>(root);
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(300f, 40f);
            rect.localPosition = new Vector3(0f, height, 0f);
            rect.localRotation = Quaternion.identity;

            // Une unité d'interface pour cent d'échelle : l'étiquette fait ainsi trois unités de
            // large, à la mesure d'un personnage et non de l'écran.
            rect.localScale = Vector3.one * 0.01f;

            TMP_Text label = CreateAnchoredLabel(root.transform, "Name", string.Empty, 28, Vector2.zero, new Vector2(300f, 40f));

            PlayerNameplate nameplate = EnsureComponent<PlayerNameplate>(root);
            EditorSerialization.SetReference(nameplate, "_label", label);
        }

        /// <summary>
        /// Suspend une barre de vie au-dessus d'une pièce.
        ///
        /// Fille de la pièce et non posée dans la scène : le pion se dédouble en se recopiant tout
        /// entier, et une barre restée à part n'aurait suivi aucun des deux.
        /// </summary>
        public static void BuildPieceHealthBar(ChessPiece piece)
        {
            GameObject root = CreateChild(piece.transform, "HealthBar");

            Canvas canvas = EnsureComponent<Canvas>(root);
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(180f, 48f);
            rect.localPosition = new Vector3(0f, 1.4f, 0f);
            rect.localRotation = Quaternion.identity;

            // Une unité d'interface pour cent d'échelle : la barre fait ainsi moins de deux
            // unités de large, à la mesure de la pièce et non de l'écran.
            rect.localScale = Vector3.one * 0.01f;

            GameObject track = CreateChild(root.transform, "Track");
            EnsureImage(track, new Color(0f, 0f, 0f, 0.65f));

            RectTransform trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0.5f, 0f);
            trackRect.anchorMax = new Vector2(0.5f, 0f);
            trackRect.pivot = new Vector2(0.5f, 0f);
            trackRect.anchoredPosition = Vector2.zero;
            trackRect.sizeDelta = new Vector2(180f, 16f);

            GameObject fill = CreateChild(track.transform, "Fill");
            Image fillImage = EnsureImage(fill, new Color(0.85f, 0.3f, 0.3f, 0.95f));
            Stretch(fill.GetComponent<RectTransform>());
            MakeHorizontalFill(fillImage);

            TMP_Text label = CreateAnchoredLabel(root.transform, "Name", piece.DisplayName, 20, new Vector2(0f, 0f), new Vector2(180f, 26f));

            // L'annonce se pose au-dessus du nom, hors de la barre : c'est le seul élément qui doit
            // accrocher l'œil de quelqu'un qui regardait ailleurs dans la salle.
            TMP_Text action = CreateAnchoredLabel(root.transform, "Action", string.Empty, 16, new Vector2(0f, 26f), new Vector2(320f, 22f));

            ChessPieceHud hud = EnsureComponent<ChessPieceHud>(root);
            EditorSerialization.SetReference(hud, "_piece", piece);
            EditorSerialization.SetReference(hud, "_fill", fillImage);
            EditorSerialization.SetReference(hud, "_label", label);
            EditorSerialization.SetReference(hud, "_actionLabel", action);
            EditorSerialization.SetBool(hud, "_faceCamera", true);
        }

        /// <summary>
        /// Monte la barre de boss du roi : à l'écran et non au-dessus de sa tête, parce qu'un boss
        /// se combat en le regardant, et qu'on ne doit pas avoir à lever les yeux pour savoir où
        /// en est le combat.
        /// </summary>
        public static void BuildChessBossBar(ChessPiece king)
        {
            GameObject canvas = EnsureCanvas("ChessBossCanvas");

            GameObject root = CreateChild(canvas.transform, "KingBar");
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -24f);
            rect.sizeDelta = new Vector2(720f, 72f);

            GameObject frame = CreateChild(root.transform, "Frame");
            EnsureImage(frame, new Color(0f, 0f, 0f, 0.5f));
            Stretch(frame.GetComponent<RectTransform>());

            TMP_Text label = CreateAnchoredLabel(frame.transform, "Name", king.DisplayName, BodySize, new Vector2(0f, -6f), new Vector2(720f, 28f));
            Image health = CreateBar(frame.transform, "HealthTrack", new Vector2(0f, -38f), new Vector2(680f, 22f), new Color(0.8f, 0.7f, 0.25f, 0.95f));

            // Sous le cadre et non dedans, comme pour l'alien : l'annonce d'un boss doit se lire
            // sans quitter des yeux le boss lui-même.
            TMP_Text action = CreateAnchoredLabel(root.transform, "Action", string.Empty, 28, new Vector2(0f, -80f), new Vector2(720f, 34f));

            ChessPieceHud hud = EnsureComponent<ChessPieceHud>(root);
            EditorSerialization.SetReference(hud, "_piece", king);
            EditorSerialization.SetReference(hud, "_fill", health);
            EditorSerialization.SetReference(hud, "_label", label);
            EditorSerialization.SetReference(hud, "_actionLabel", action);
            EditorSerialization.SetReference(hud, "_visuals", frame);
            EditorSerialization.SetBool(hud, "_faceCamera", false);
        }

        private static void BuildCrosshair(Transform parent)
        {
            GameObject root = CreateChild(parent, "Crosshair");
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(48f, 48f);

            Image ring = CreateCenteredImage(root.transform, "Ring", CrosshairSpriteBuilder.BuildRing(), 48f);

            // L'anneau se referme en tournant depuis le haut : c'est le sens d'une horloge, donc
            // celui qu'on lit sans avoir à l'apprendre.
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 1f;

            Image dot = CreateCenteredImage(root.transform, "Dot", CrosshairSpriteBuilder.BuildDot(), 48f);

            Crosshair crosshair = EnsureComponent<Crosshair>(root);
            EditorSerialization.SetReference(crosshair, "_ring", ring);
            EditorSerialization.SetReference(crosshair, "_dot", dot);
        }

        private static Image CreateCenteredImage(Transform parent, string name, Sprite sprite, float size)
        {
            GameObject go = CreateChild(parent, name);
            Image image = EnsureComponent<Image>(go);
            image.sprite = sprite;
            image.color = new Color(1f, 1f, 1f, 0.85f);

            // Le viseur ne doit intercepter aucun clic : posé au centre, il masquerait sinon ce
            // qui s'y trouve dans les panneaux ouverts.
            image.raycastTarget = false;

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);
            return image;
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
            MakeSelfSizing(panel);
            layout.spacing = 12f;

            GameObject cardsRoot = CreateChild(panel.transform, "Cards");
            HorizontalLayoutGroup cardsLayout = EnsureComponent<HorizontalLayoutGroup>(cardsRoot);
            cardsLayout.spacing = 16f;
            cardsLayout.childForceExpandWidth = true;
            cardsLayout.childControlWidth = true;

            // La rangée mesure ses cartes et leur donne à toutes la hauteur de la plus haute.
            // Sans cela elle n'annonçait aucune hauteur au panneau : les cartes gardaient les cent
            // pixels de leur rectangle de départ, leur contenu débordait par le bas sur le statut et
            // sur le bouton de fermeture, et le panneau se refermait sur trois boîtes vides.
            cardsLayout.childControlHeight = true;
            cardsLayout.childForceExpandHeight = true;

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
        /// <summary>
        /// Une invite d'approche pour un poste de niveau — la barre, le canon.
        ///
        /// Ces deux postes n'en avaient aucune : rien ne disait qu'ils existaient, et il fallait
        /// presser la touche d'interaction au bon endroit pour découvrir qu'il s'y trouvait
        /// quelque chose. Le hub annonce ses trois points d'intérêt depuis toujours ; il n'y avait
        /// pas de raison qu'un navire soit plus avare.
        ///
        /// L'ordre des invites sur l'écran est celui de leur montage : la seconde est posée plus
        /// haut que la première, sans quoi deux postes atteints ensemble s'écriraient l'un sur
        /// l'autre.
        /// </summary>
        public static GameObject BuildStationPrompt(string name, string text, float height)
        {
            GameObject canvas = EnsureCanvas("StationPromptCanvas");
            GameObject prompt = BuildPrompt(canvas.transform, name, text);
            prompt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, height);
            return prompt;
        }

        private static GameObject BuildPrompt(Transform parent, string name, string text)
        {
            GameObject prompt = EnsurePanel(parent, name, new Vector2(420f, 56f));
            RectTransform rect = prompt.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f);

            EnsureVerticalLayout(prompt);
            MakeSelfSizing(prompt);
            CreateLabel(prompt.transform, "Label", text, BodySize);

            prompt.SetActive(false);
            return prompt;
        }

        private static ShopPanel BuildShop(Transform parent)
        {
            // Cinq colonnes dont un bouton de cent quatre-vingts points ne tiennent pas dans six
            // cent quarante : il restait moins de cent points par libellé, soit quatre caractères.
            GameObject panel = EnsurePanel(parent, "ShopPanel", new Vector2(900f, 480f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            MakeSelfSizing(panel);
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
            GameObject panel = EnsurePanel(parent, "ArmoryPanel", new Vector2(880f, 420f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(panel);
            MakeSelfSizing(panel);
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
            EnsureRowLayout(row, 10f);

            // Les chiffres de l'arme prennent le plus de place : c'est la seule colonne qui porte
            // trois valeurs, et la seule sur laquelle on compare deux armes.
            TMP_Text name = AsCell(CreateLabel(row.transform, "Name", "ARME", BodySize), 1.6f);
            TMP_Text stats = AsCell(CreateLabel(row.transform, "Stats", "—", BodySize), 4.2f);
            TMP_Text state = AsCell(CreateLabel(row.transform, "State", string.Empty, BodySize), 1.2f, TextAlignmentOptions.Right);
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
            EnsureRowLayout(row, 12f);

            // L'armement a quitté cet écran pour l'armurerie du hub, et le retrait n'a plus lieu
            // d'être depuis que la composition est celle des connectés. Ce que des montages
            // antérieurs ont posé doit disparaître, sinon il resterait affiché sans rien dire.
            DestroyChild(row.transform, "Weapon");
            DestroyChild(row.transform, "WeaponLabel");
            DestroyChild(row.transform, "Remove");

            TMP_Text name = AsCell(CreateLabel(row.transform, "Name", $"Joueur {index}", BodySize), 1f);

            SessionPlayerRow component = EnsureComponent<SessionPlayerRow>(row);
            EditorSerialization.SetReference(component, "_nameLabel", name);

            return component;
        }

        private static LevelOfferCard BuildOfferCard(Transform parent, Difficulty difficulty)
        {
            GameObject card = CreateChild(parent, $"Card{difficulty}");
            EnsureImage(card, new Color(0f, 0f, 0f, 0.25f));
            VerticalLayoutGroup layout = EnsureVerticalLayout(card);
            layout.spacing = 6f;

            TMP_Text pool = CreateLabel(card.transform, "Pool", difficulty.ToString().ToUpperInvariant(), 18);
            TMP_Text name = CreateLabel(card.transform, "Name", "—", BodySize);

            // La phrase du niveau, plus petite et sur plusieurs lignes : c'est le seul texte de la
            // carte qui dise ce qu'on va y faire. La hauteur est réservée d'avance, sans quoi les
            // trois cartes n'auraient pas la même selon la longueur de ce qu'elles annoncent.
            TMP_Text description = CreateLabel(card.transform, "Description", string.Empty, 15);
            description.alignment = TextAlignmentOptions.Top;
            EnsureComponent<LayoutElement>(description.gameObject).minHeight = 76f;

            TMP_Text reward = CreateLabel(card.transform, "Reward", $"Gain : {LevelReward.ForDifficulty(difficulty)}", 16);
            Button launch = CreateButton(card.transform, "Launch", "Lancer");

            LevelOfferCard component = EnsureComponent<LevelOfferCard>(card);
            EditorSerialization.SetEnum(component, "_difficulty", (int)difficulty);
            EditorSerialization.SetReference(component, "_difficultyLabel", pool);
            EditorSerialization.SetReference(component, "_nameLabel", name);
            EditorSerialization.SetReference(component, "_descriptionLabel", description);
            EditorSerialization.SetReference(component, "_rewardLabel", reward);
            EditorSerialization.SetReference(component, "_launchButton", launch);

            return component;
        }

        private static UpgradeTrackRow BuildUpgradeRow(Transform parent)
        {
            GameObject row = CreateChild(parent, "UpgradeRowTemplate");
            EnsureRowLayout(row, 10f);

            // Cinq colonnes sur une même ligne : les poids donnent au libellé et à l'effet la
            // place qu'il leur faut, et laissent aux paliers et au prix ce qui suffit à les lire.
            TMP_Text name = AsCell(CreateLabel(row.transform, "Name", "PISTE", BodySize), 2.2f);
            TMP_Text tiers = AsCell(CreateLabel(row.transform, "Tiers", "● ○ ○", BodySize), 1.1f, TextAlignmentOptions.Center);
            TMP_Text effect = AsCell(CreateLabel(row.transform, "Effect", "—", BodySize), 2.4f);
            TMP_Text price = AsCell(CreateLabel(row.transform, "Price", "0", BodySize), 1f, TextAlignmentOptions.Right);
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
            // Par CreateChild, et non par un FindChild qui reprendrait le panneau sans y toucher :
            // un panneau retrouvé doit se remettre à sa place dans l'ordre de construction comme
            // n'importe quel autre enfant. Sans cela, le voile du menu principal — créé avant le
            // panneau, donc dernier au moment où il naît — restait devant lui sur une scène déjà
            // montée, et recouvrait le menu d'un noir qui prenait tous les clics.
            GameObject panel = CreateChild(parent, name);
            Skin(EnsureImage(panel, UiTheme.Panneau), UiSkin.Panel);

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

        /// <summary>
        /// L'intitulé d'une section : petit, en capitales, dans le ton d'accent. Il ne se lit pas
        /// vraiment — il sépare, ce qui est tout ce qu'on lui demande. Sans lui, le pseudo, les
        /// sauvegardes et les actions forment une seule colonne où l'œil ne trouve pas de prise.
        /// </summary>
        private static TMP_Text Heading(Transform parent, string name, string text)
        {
            TMP_Text label = CreateLabel(parent, name, text, UiTheme.TailleSection);
            label.color = UiTheme.Section;
            label.characterSpacing = 8f;
            return label;
        }

        /// <summary>
        /// Un blanc dans une pile verticale. Une pile n'a qu'un écart, le même partout ; c'est ce
        /// qui permet d'en ouvrir un plus grand là où un groupe se termine.
        /// </summary>
        private static void Spacer(Transform parent, string name)
        {
            GameObject go = CreateChild(parent, name);
            EnsureSize(go, new Vector2(1f, UiTheme.EcartLarge));
        }

        private static TMP_Text CreateLabel(Transform parent, string name, string text, int size)
        {
            GameObject go = CreateChild(parent, name);
            TextMeshProUGUI label = EnsureComponent<TextMeshProUGUI>(go);
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;

            // Le blanc pur est le seul ton que TMP donne par défaut, et il tranche durement sur un
            // panneau sombre. Celui du thème est à peine cassé ; les appelants qui veulent autre
            // chose l'écrivent après, comme le fait le bouton pour son intitulé.
            label.color = UiTheme.Texte;

            // Le retour à la ligne est posé ici, et non laissé au réglage par défaut de TMP : une
            // étiquette montée par script ne le reçoit jamais. TMP ne charge ses réglages par défaut
            // qu'à l'éveil d'un texte dont la taille de police vaut encore -99 ; la fixer au montage
            // consomme ce témoin, et le champ garde alors sa valeur de déclaration, qui est NoWrap.
            // Une phrase de plusieurs lignes s'affichait ainsi sur une seule, débordant sa carte des
            // deux côtés et recouvrant celles d'à côté.
            label.textWrappingMode = TextWrappingModes.Normal;

            // Le débordement est laissé tel quel ici, et coupé sur les seules cellules de tableau,
            // par AsCell. La coupure de TMP est tout ou rien : un texte qui ne tient pas dans la
            // hauteur de son rectangle n'est pas raccourci, il n'est pas dessiné du tout. Sur une
            // étiquette dont un groupe de disposition calcule la hauteur au point près, un pixel
            // manquant suffirait alors à la faire disparaître — ce qui est bien pire que déborder.
            return label;
        }

        /// <summary>
        /// Fait d'une étiquette une cellule de tableau : une seule ligne, coupée par des points de
        /// suspension, et une largeur qui vient du partage de la ligne et non de son contenu.
        ///
        /// Sans elle, une rangée distribuait ses colonnes selon la largeur du texte de chacune :
        /// une amélioration au libellé un peu long réduisait ses voisines en dessous du lisible,
        /// et la même rangée n'avait pas deux fois la même forme d'une ligne à l'autre.
        ///
        /// Le retour à la ligne est coupé à dessein. Une cellule qui s'enroule sur deux lignes
        /// grandit en hauteur, pousse la rangée, et fait déborder le panneau par le bas — où elle
        /// recouvre alors le bouton de fermeture.
        /// </summary>
        private static TMP_Text AsCell(TMP_Text label, float share, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;

            LayoutElement element = EnsureComponent<LayoutElement>(label.gameObject);
            element.minWidth = 0f;
            element.preferredWidth = 0f;
            element.flexibleWidth = share;

            // Une hauteur de ligne franche, et non celle que la rangée voudra bien laisser : la
            // coupure de TMP ne dessine rien du tout quand le texte ne tient pas en hauteur, et
            // une cellule d'un pixel trop courte serait vide au lieu d'être raccourcie.
            element.minHeight = label.fontSize * 1.5f;
            element.preferredHeight = label.fontSize * 1.5f;
            return label;
        }

        /// <summary>
        /// Prépare une rangée à colonnes : l'espace se partage selon les poids donnés aux cellules,
        /// et non également entre tout ce qui s'y trouve. Sans cela, le bouton de la rangée
        /// s'étirerait comme le reste et mangerait la place du texte.
        /// </summary>
        private static HorizontalLayoutGroup EnsureRowLayout(GameObject row, float spacing)
        {
            HorizontalLayoutGroup layout = EnsureComponent<HorizontalLayoutGroup>(row);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            return layout;
        }

        private static Button CreateButton(Transform parent, string name, string label)
        {
            return CreateButton(parent, name, label, UiTheme.Bouton.Neutre);
        }

        /// <summary>
        /// Un bouton, coloré selon ce qu'il fait — voir <see cref="UiTheme.Bouton"/>. C'est le seul
        /// endroit du montage qui décide de l'apparence d'un bouton, et le seul qui ait à la
        /// connaître.
        /// </summary>
        private static Button CreateButton(Transform parent, string name, string label, UiTheme.Bouton kind)
        {
            GameObject go = CreateChild(parent, name);
            Image background = Skin(EnsureImage(go, UiTheme.Fond(kind)), UiSkin.Button);
            Button button = EnsureComponent<Button>(go);
            SetPressedSprite(button, background);
            CreateLabel(go.transform, "Label", label, UiTheme.TailleCorps).color = UiTheme.Intitule(kind);
            go.GetComponent<RectTransform>().sizeDelta = s_buttonSize;
            EnsureSize(go, s_buttonSize);
            return button;
        }

        /// <summary>
        /// Monte un champ de saisie. TMP en réclame trois morceaux : un cadre, une zone découpée
        /// où le texte ne peut pas déborder, et deux libellés superposés — ce qu'on tape, et ce
        /// qui s'affiche tant qu'on n'a rien tapé.
        /// </summary>
        private static TMP_InputField CreateInputField(Transform parent, string name, string placeholderText)
        {
            GameObject go = CreateChild(parent, name);
            Image background = Skin(EnsureImage(go, new Color(1f, 1f, 1f, 0.12f)), UiSkin.Field);
            go.GetComponent<RectTransform>().sizeDelta = s_fieldSize;
            EnsureSize(go, s_fieldSize);

            GameObject area = CreateChild(go.transform, "TextArea");
            RectTransform areaRect = area.GetComponent<RectTransform>();
            Stretch(areaRect);
            areaRect.offsetMin = new Vector2(12f, 6f);
            areaRect.offsetMax = new Vector2(-12f, -6f);
            EnsureComponent<RectMask2D>(area);

            TMP_Text placeholder = CreateLabel(area.transform, "Placeholder", placeholderText, BodySize);
            TMP_Text text = CreateLabel(area.transform, "Text", string.Empty, BodySize);
            Stretch(placeholder.rectTransform);
            Stretch(text.rectTransform);

            TMP_InputField field = EnsureComponent<TMP_InputField>(go);
            field.targetGraphic = background;
            field.textViewport = areaRect;
            field.textComponent = text;
            field.placeholder = placeholder;

            // Le code est tiré dans un alphabet sans minuscules ; le saisir en majuscules évite
            // d'avoir à expliquer que la casse ne compte pas.
            field.characterLimit = NetworkLauncher.CodeLength;
            field.characterValidation = TMP_InputField.CharacterValidation.None;
            field.onFocusSelectAll = true;
            field.lineType = TMP_InputField.LineType.SingleLine;

            return field;
        }

        /// <summary>
        /// Fait d'une image une jauge qui se vide par la gauche.
        ///
        /// Le sprite est ce qui la rend possible : une image sans sprite dessine un rectangle
        /// plein et ignore son remplissage, si bien qu'une barre de vie montée sans lui reste
        /// éternellement pleine — sans qu'aucune erreur ne le dise.
        /// </summary>
        private static void MakeHorizontalFill(Image image)
        {
            image.sprite = CrosshairSpriteBuilder.BuildBar();
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillAmount = 1f;
        }

        /// <summary>Colle un rectangle aux bords de son parent, sans marge.</summary>
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Déclare la taille voulue d'un élément placé dans un groupe de disposition. Sans elle,
        /// un groupe qui contrôle la taille de ses enfants n'a rien à demander à un objet qui ne
        /// porte ni texte ni groupe — il lui accorde zéro, et le bouton disparaît.
        /// </summary>
        private static void EnsureSize(GameObject go, Vector2 size)
        {
            LayoutElement element = EnsureComponent<LayoutElement>(go);
            element.minHeight = size.y;
            element.preferredHeight = size.y;
            element.minWidth = size.x;
            element.preferredWidth = size.x;
        }

        private static Image EnsureImage(GameObject go, Color color)
        {
            Image image = EnsureComponent<Image>(go);
            image.color = color;
            return image;
        }

        /// <summary>
        /// Fait s'enfoncer le bouton quand on appuie dessus.
        ///
        /// Le kit donne une tranche aux boutons au repos et pas à ceux qu'on presse : échanger les
        /// deux sprites suffit à ce que le bouton descende sous le doigt, ce qu'aucun changement de
        /// teinte ne rend aussi bien. Sans kit, on garde le fondu de couleur d'origine — un bouton
        /// en aplat n'a pas de tranche à perdre.
        /// </summary>
        private static void SetPressedSprite(Button button, Image background)
        {
            Sprite pressed = UiSkin.Find(UiSkin.ButtonPressed);

            if (pressed == null || background.sprite == null)
            {
                return;
            }

            button.targetGraphic = background;
            button.transition = Selectable.Transition.SpriteSwap;

            SpriteState state = button.spriteState;
            state.pressedSprite = pressed;
            state.selectedSprite = background.sprite;
            state.highlightedSprite = background.sprite;
            state.disabledSprite = pressed;
            button.spriteState = state;
        }

        /// <summary>
        /// Pose l'image d'un rôle de la peau d'interface, quand le kit a été récupéré.
        ///
        /// La teinte n'est pas touchée : elle vient de l'appelant, qui la tient de la palette, et
        /// c'est ce qui permet d'habiller sans repeindre. Le sprite du kit est gris pour cette
        /// raison — voir <see cref="UiSkin"/>.
        ///
        /// La découpe en neuf est ce qui rend le sprite utilisable : sans elle, un cadre étiré à la
        /// taille d'un panneau aurait des coins déformés et un liseré qui bave.
        /// </summary>
        private static Image Skin(Image image, string role)
        {
            Sprite sprite = UiSkin.Find(role);

            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }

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

        /// <summary>
        /// Fait suivre au panneau la hauteur de ce qu'il contient.
        ///
        /// Une pile dont la somme des éléments dépassait la hauteur écrite au montage débordait par
        /// le bas, hors du fond sombre : les derniers éléments se retrouvaient posés sur le décor,
        /// ou sur ce qu'un autre panneau affichait dessous. Un panneau qui mesure son contenu ne
        /// peut plus déborder, et lui ajouter une ligne — un champ de pseudo, une jauge — ne
        /// demande plus de corriger un chiffre à la main.
        ///
        /// À réserver aux panneaux de tête. Un ajusteur posé sur une pile déjà contenue dans une
        /// autre se disputerait la hauteur avec elle : une pile imbriquée annonce déjà la hauteur
        /// qu'il lui faut à celle qui la porte, et n'a rien à ajuster elle-même.
        /// </summary>
        private static void MakeSelfSizing(GameObject panel)
        {
            // Seule la hauteur est ajustée : la largeur reste celle qu'on a donnée au panneau,
            // qui décide de la place laissée aux colonnes.
            ContentSizeFitter fitter = EnsureComponent<ContentSizeFitter>(panel);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }
    }
}
