using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Rushitadel.Progression;
using Rushitadel.Player;
using Rushitadel.Power;
using Rushitadel.World;

namespace Rushitadel.Presentation
{
    public sealed partial class GameFrontend
    {
        private Text progressText, resourcesText, healthText, powerText, bossText;
        private Image xpFill, hpFill, powerFill, bossFill;
        private Image twinWaterFill, twinElectricFill;
        private Text twinWaterText, twinElectricText;
        private int augmentSlot = 1, augmentChoice = -1, webSelection = -1;
        private int nextThemeSelection = -1;
        private RectTransform battleProgress, battleResources, battleBoss;
        private const float ResourceBarWidth = 304;

        public void ShowBattle()
        {
            NewPage("game", false); Time.timeScale = IsTransitioning ? 0 : 1;
            if (CampaignDirector.Instance == null) return;
            battleProgress = Rect(content, "Battle progress", 0, 0, 350, 74);
            HudSurface(battleProgress, "Progress shade", 0, 0, 350, 74, new Color(0.06f, .08f, .12f, .42f));
            progressText = Label(battleProgress, "", 12, 5, 326, 64, 22);

            battleResources = Rect(content, "Bottom resource bars", 0, 0, 1024, 76);
            AddResource(0, "HP", new Color32(235, 76, 82, 245), out healthText, out hpFill);
            AddResource(344, "XP", new Color32(65, 150, 245, 245), out resourcesText, out xpFill);
            AddResource(688, "Power", new Color32(173, 129, 209, 190), out powerText, out powerFill);

            battleBoss = Rect(content, "Boss encounter HUD", 0, 0, 720, 112);
            HudSurface(battleBoss, "Boss shade", 0, 0, 720, 112, new Color(.06f, .08f, .12f, .5f));
            bossText = Label(battleBoss, "", 16, 4, 688, 36, 23, TextAnchor.MiddleCenter);
            bossFill = HudSurface(battleBoss, "Boss HP", 16, 51, 688, 12, new Color32(210,116,82,210));
            twinWaterText = Label(battleBoss, "", 16, 42, 328, 32, 21);
            twinElectricText = Label(battleBoss, "", 376, 42, 328, 32, 21);
            twinWaterFill = HudSurface(battleBoss, "Water Boss HP", 16, 85, 328, 10, new Color32(90,200,240,210));
            twinElectricFill = HudSurface(battleBoss, "Electric Boss HP", 376, 85, 328, 10, new Color32(244,199,80,210));
            foreach (var label in new[] {progressText, healthText, resourcesText, powerText, bossText, twinWaterText, twinElectricText})
            {
                var shadow = label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0, 0, 0, .85f);
                shadow.effectDistance = new Vector2(1, -1);
            }
            UpdateBattleHud();
        }

        private Image HudSurface(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            var image = Image(parent, name, x, y, width, height, color);
            image.sprite = null; image.material = null; image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void AddResource(float x, string name, Color color, out Text text, out Image fill)
        {
            var root = Rect(battleResources, name + " resource", x, 0, 336, 76);
            HudSurface(root, name + " shade", 0, 0, 336, 76, new Color(.06f, .08f, .12f, .68f));
            text = Label(root, "", 16, 5, ResourceBarWidth, 34, 23);
            HudSurface(root, name + " track", 16, 48, ResourceBarWidth, 16, new Color(0, 0, 0, .55f));
            fill = HudSurface(root, name + " pixels", 16, 48, ResourceBarWidth, 16, color);
        }

        private void UpdateBattleHud()
        {
            var d = CampaignDirector.Instance;
            if (page != "game" || d == null || !d.Initialized || progressText == null) return;
            var h = PlayerHealth.Instance;
            if (h == null) return;
            LayoutBattleSides();
            string next = d.State.phase == RunPhase.Boss ? "보스전" : $"웨이브 {d.Spawned}/{d.SpawnBudget} · 남은 적 {Rushitadel.Combat.EnemyRegistry.ActiveEnemies.Count()}";
            progressText.text = $"STAGE {d.Stage}/3 · R{d.Round}/3\n{next}";
            var p = h.GetComponent<PlayerPower>(); var e = d.Experience;
            healthText.text = $"HP  {h.CurrentHealth:0} / {h.MaximumHealth:0}";
            resourcesText.text = $"경험치  LV {e.Level} · {e.CurrentGaugeExperience}/100";
            powerText.text = $"동력  {p.CurrentPower:0} / {p.MaximumPower:0}";
            hpFill.rectTransform.sizeDelta = new Vector2(Mathf.Round(ResourceBarWidth * h.NormalizedHealth), 16);
            xpFill.rectTransform.sizeDelta = new Vector2(Mathf.Round(ResourceBarWidth * e.NormalizedGauge), 16);
            powerFill.rectTransform.sizeDelta = new Vector2(Mathf.Round(ResourceBarWidth * p.NormalizedPower), 16);

            bool alive = d.Boss != null && d.Boss.Health.IsAlive && d.State.phase == RunPhase.Boss;
            bool twins = alive && d.Boss.Kind == BossKind.Twins;
            battleBoss.gameObject.SetActive(alive);
            bossFill.gameObject.SetActive(alive && !twins);
            twinWaterFill.gameObject.SetActive(twins); twinElectricFill.gameObject.SetActive(twins);
            twinWaterText.gameObject.SetActive(twins); twinElectricText.gameObject.SetActive(twins);
            if (twins)
            {
                var water = d.Boss.TwinHealth(0); var electric = d.Boss.TwinHealth(1);
                twinWaterText.text = water != null ? $"수압  {water.CurrentHealth:0}/{water.MaximumHealth:0}" : "수압 · 격파";
                twinElectricText.text = electric != null ? $"전격  {electric.CurrentHealth:0}/{electric.MaximumHealth:0}" : "전격 · 격파";
                twinWaterFill.rectTransform.sizeDelta = new Vector2(water != null ? 328 * water.CurrentHealth / water.MaximumHealth : 0, 10);
                twinElectricFill.rectTransform.sizeDelta = new Vector2(electric != null ? 328 * electric.CurrentHealth / electric.MaximumHealth : 0, 10);
            }
            if (alive)
            {
                bossText.text = $"{d.Boss.DisplayName} · {d.Boss.Phase+1}단계";
                bossFill.rectTransform.sizeDelta = new Vector2(Mathf.Round(688 * d.Boss.Health.CurrentHealth / d.Boss.Health.MaximumHealth), 12);
            }
            if (ForwardPressureController.Instance != null && ForwardPressureController.Instance.InDanger)
                progressText.text += " · 후방 위험!";
        }

        private void LayoutBattleSides()
        {
            if (battleProgress == null || battleResources == null || battleBoss == null) return;
            float width = canvas.pixelRect.width / canvas.scaleFactor;
            float height = canvas.pixelRect.height / canvas.scaleFactor;
            float left = (1920 - width) * .5f, top = (1080 - height) * .5f;
            float scale = Mathf.Min(1, Mathf.Max(1, width - 32) / 1024);
            battleResources.localScale = Vector3.one * scale;
            battleResources.anchoredPosition = new Vector2((1920 - 1024 * scale) * .5f, -(top + height - 16 - 76 * scale));
            battleProgress.anchoredPosition = new Vector2(left + 16, -top - 16);
            battleProgress.gameObject.SetActive(!BossTestController.PanelVisible);
            // Keep boss health clear of the progress label on narrower windows.
            battleBoss.localScale = Vector3.one * scale;
            float bossTop = width < 1480 ? 100 : 16;
            battleBoss.anchoredPosition = new Vector2((1920 - 720 * scale) * .5f, -top - bossTop);
        }
        private RectTransform SafePanel(string title)
        {
            Time.timeScale = 0; NewPage("maintenance", false);
            Image(content, "Safe shade", 0, 0, 1920, 1080, new Color(0.03f,.07f,.10f,.9f));
            return Panel(title);
        }
        public void ShowAugments()
        {
            var d = CampaignDirector.Instance;
            if (d == null || d.PendingAugments <= 0) { d?.ReopenPage(); return; }
            if(d.NeedsFirstForms){ShowTransformations();return;}
            var p = SafePanel($"LV {d.Experience.Level} · 포탑 증강 3택1"); page = "augment";
            Label(p, $"남은 선택 {d.PendingAugments}회 · 적용할 포탑을 선택하세요. 선택 중 전투는 정지합니다.", 45, 100, 1120, 65, 24);
            for (int i = 1; i <= 6; i++)
            {
                int slot = i;
                Button(p, (augmentSlot == slot ? "▶ " : "") + "T"+slot, 60+(i-1)*180, 175, 165, 60, () => { augmentSlot = slot; ShowAugments(); });
            }
            var offers=d.OfferedUpgrades(augmentSlot);
            if(!offers.Contains(augmentChoice))augmentChoice=-1;
            for (int i = 0; i < offers.Length; i++)
            {
                int kind = offers[i]; int rank = TurretAugments.Rank(augmentSlot,kind);
                Button(p, (augmentChoice == kind ? "▶ 선택\n" : "") + TurretAugments.Names[kind] + $"\n\nT{augmentSlot} · "+(kind==2?"고유":"공통")+"\n" + TurretAugments.Description(CampaignDirector.Form(augmentSlot),kind) + $"\n현재 {rank} → {rank+1} / {TurretAugments.Caps[kind]}",
                    45+i*380, 280, 350, 285, () => { augmentChoice = kind; ShowAugments(); });
                var icon=Image(p,"Augment icon "+kind,183+i*380,575,64,64,Color.white);
                icon.sprite=RetroUiArt.Icon(kind switch {0=>12,1=>3,2=>6,3=>15,4=>14,_=>10});
                icon.raycastTarget=false;icon.preserveAspect=true;
            }
            Label(p, "선택한 T번호에 적용 · 해당 변형에 효과가 없는 일반 강화는 선택할 수 없습니다.", 60, 660, 1080, 55, 24);
            Button(p, "선택 확정", 780, 735, 350, 75, () => {
                if (d.ChooseUpgrade(augmentSlot, augmentChoice)) { augmentChoice = -1; d.ReopenPage(); }
            }, augmentChoice >= 0&&offers.Contains(augmentChoice));
            if(offers.Length==0)Button(p,"모든 증강 완료 · 정비 보상",60,735,650,75,()=>{if(d.ChooseCompletionReward(augmentSlot))d.ReopenPage();});
            back = ShowPause;
        }
        public void ShowMaintenance()
        {
            CampaignDirector.Instance.CompleteRoundRecovery();
        }
        public void ShowNextTheme()
        {
            var d = CampaignDirector.Instance; var p = SafePanel($"STAGE {d.Stage+1} · 테마 선택"); page = "next-theme";
            ExpandThemePanel(p);
            Label(p, "이미 방문한 테마는 제외됩니다. 다음 스테이지도 총 3라운드입니다.", 55, 120, 1100, 70, 25);
            for (int i = 0; i < 2; i++)
            {
                int theme = d.State.themeChoices[i];
                ThemeCard(p, theme, nextThemeSelection == theme, 60+i*690, 230, 630, 374,
                    () => { nextThemeSelection = theme; ShowNextTheme(); });
            }
            Button(p, "테마 확정 · 출발", 750, 710, 630, 75, () => { d.SelectTheme(nextThemeSelection); nextThemeSelection = -1; }, d.State.themeChoices.Contains(nextThemeSelection));
            back = ShowPause;
        }
        public void ShowRunResult(bool won)
        {
            var d = CampaignDirector.Instance;
            if (d == null) return;
            BuildResult(won, $"도달 STAGE {d.Stage}/3 · ROUND {d.Round}/3\n보스 격파 {d.State.defeatedBosses}/3 · LV {d.Experience.Level}\n총 XP {d.Experience.TotalExperience} · 포탑 증강 {d.State.augmentsChosen}개\nWeb {d.State.web.Count(v => v)}개");
            if (!resultCuePlayed && Application.isPlaying)
            {
                resultCuePlayed=true;
                audioSource.PlayOneShot(won ? clearClip : defeatClip);
            }
            back = () => ConfirmQuit(() => ShowRunResult(won));
        }
        private void BuildResult(bool won, string summary)
        {
            var p = SafePanel(won ? "CLEAR · 성채 돌파" : "GAME OVER · 코어 소실"); page = "result";
            var emblem=Image(p,"Result emblem",460,115,280,280,Color.white);
            emblem.sprite=RetroUiArt.Result(won);emblem.preserveAspect=true;emblem.raycastTarget=false;
            Label(p,won?"세 개의 스테이지를 모두 돌파했습니다":"이번 원정은 여기서 마무리됩니다",150,400,900,55,30,TextAnchor.MiddleCenter);
            Label(p,summary,150,470,900,180,28,TextAnchor.MiddleCenter);
            Button(p,"타이틀로",360,715,480,80,()=>Load("Title"));
            if(Application.isPlaying)p.gameObject.AddComponent<ResultUiMotion>().Initialize(emblem.rectTransform,won);
        }

        private void ShowTurret(int slot)
        {
            Time.timeScale = 0; var d = CampaignDirector.Instance;
            Confirm($"T{slot} · {Rushitadel.Combat.TurretForms.Names[CampaignDirector.Form(slot)]}\n화력 {CampaignDirector.Rank(slot,0)} / 속도 {CampaignDirector.Rank(slot,1)} / 관통 {CampaignDirector.Rank(slot,2)}\n변형은 고유 타격 상한을 사용합니다.\n레벨업 시 추가 증강을 선택합니다.", d.ReopenPage, d.ReopenPage);
        }
    }
}
