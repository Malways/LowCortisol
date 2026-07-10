using System.Collections;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 화재경보 타워. 1초마다 난수를 굴려 낮은 확률로 화재경보를 울린다.
    /// 경보가 울리면 소리를 재생하고, 사장을 제외한 모든 적을 각각 확률적으로 Scared 상태로 만든다.
    /// </summary>
    public class HumidTower : MonoBehaviour, ITooltipTarget, ISellableTower, IUpgradableTower, ILunchBuffable
    {
        [Header("정보 (툴팁 표시)")]
        [SerializeField] private string towerName = "화재경보기";
        [TextArea]
        [SerializeField] private string description = "가끔 오작동해 적들을 겁먹게 한다.";

        [Header("업그레이드")]
        [Tooltip("업그레이드 단계 (기본 0).")]
        [SerializeField] private int upgradeLevel = 0;

        [Header("경보")]
        [Tooltip("경보 판정 주기(초).")]
        [SerializeField] private float interval = 1f;

        [Tooltip("한 번의 판정에서 경보가 울릴 확률의 분모. (1/N)")]
        [SerializeField] private int alarmChanceDenominator = 240;

        [Tooltip("경보 시 각 적이 겁먹을 확률의 분모. (1/N)")]
        [SerializeField] private int scareChanceDenominator = 8;

        [Header("사운드")]
        [Tooltip("경보음.")]
        [SerializeField] private AudioClip alarmSound;

        [Range(0f, 1f)]
        [SerializeField] private float alarmVolume = 0.6f;

        [Tooltip("경보음 반복 횟수.")]
        [SerializeField] private int alarmLoops = 3;

        [Header("이펙트")]
        [Tooltip("경보 시 화면 빨간 펄스 횟수. (ScreenFlash 필요, 0이면 생략)")]
        [SerializeField] private int screenFlashPulses = 3;

        private float _timer;

        // 모든 타워 공통 — 경보 진행 중이면 이 시각까지 새 경보를 막는다.
        private static float _alarmEndTime;
        private static bool AlarmInProgress => Time.time < _alarmEndTime;

        private void Update()
        {
            if (GameClock.AttacksPaused) return; // 점심·퇴근 후엔 쉼
            if (AlarmInProgress) return;         // 이미 경보 중이면 새 경보 안 울림 (모든 타워 공통)

            _timer += Time.deltaTime;
            if (_timer < interval) return;
            _timer -= interval;

            // 1/N 확률로 경보.
            if (Random.Range(0, Mathf.Max(1, alarmChanceDenominator)) == 0)
                RaiseAlarm();
        }

        private void RaiseAlarm()
        {
            // 경보 진행 시간 = 경보음 반복 길이. 그동안 새 경보 금지(모든 타워 공통).
            float clipLen = alarmSound != null ? alarmSound.length : 0.5f;
            _alarmEndTime = Time.time + Mathf.Max(1, alarmLoops) * clipLen;

            StartCoroutine(AlarmSoundLoop());               // 경보음 반복
            if (screenFlashPulses > 0 && ScreenFlash.Instance != null)
                ScreenFlash.Instance.Flash(screenFlashPulses); // 화면 빨간 펄스
            if (ToastMessage.Instance != null)
                ToastMessage.Instance.Show("화재 경보 발생!", "일부 직원들이 대피합니다.", 1f); // 짧게 (약 1초)

            // 사장을 제외한 모든 적을 각각 1/scareChanceDenominator 확률로 겁먹게.
            EnemySteering2D[] enemies = FindObjectsByType<EnemySteering2D>(FindObjectsSortMode.None);
            foreach (EnemySteering2D enemy in enemies)
            {
                var stats = enemy.GetComponent<EnemyStats>();
                if (stats != null && stats.Title == "사장") continue; // 사장 제외

                if (Random.Range(0, Mathf.Max(1, scareChanceDenominator)) == 0)
                    enemy.Scared();
            }
        }

        private IEnumerator AlarmSoundLoop()
        {
            if (alarmSound == null) yield break;

            for (int i = 0; i < Mathf.Max(1, alarmLoops); i++)
            {
                PlayAlarm();
                yield return new WaitForSeconds(alarmSound.length);
            }
        }

        private void PlayAlarm()
        {
            if (alarmSound == null) return;

            if (SfxManager.Instance != null)
                SfxManager.Instance.PlayOneShot(alarmSound, alarmVolume);
            else
                AudioSource.PlayClipAtPoint(alarmSound, transform.position, alarmVolume);
        }

        public string GetTooltipText() =>
            TowerTooltip.Format(towerName, description, upgradeLevel);

        // ISellableTower — 판매액은 업그레이드마다 +50.
        public int SellValue => TowerTooltip.SellValue(upgradeLevel);

        // IUpgradableTower — 판단·결제는 마스터가, 실행만 DoUpgrade.
        public bool CanUpgrade => upgradeLevel < TowerTooltip.MaxUpgradeLevel;
        public int NextUpgradeCost => TowerTooltip.UpgradeCost(upgradeLevel);

        // ILunchBuffable — 점심 상점: 발동 분모 -day*5 (확률↑).
        public TowerKind Kind => TowerKind.Humid;
        public int LunchBuffCount => 1;
        public void ApplyLunchUpgrade(int variant, int day)
        {
            alarmChanceDenominator = Mathf.Max(1, alarmChanceDenominator - day * 5);
        }

        /// <summary>결제 완료 후 실제 업그레이드 — 레벨 +1 후 효과 적용.</summary>
        public void DoUpgrade()
        {
            upgradeLevel++;
            ApplyUpgrade();
        }

        /// <summary>업그레이드마다 경보 확률 분모에 ×0.8 (분모↓ → 발동 확률↑).</summary>
        private void ApplyUpgrade()
        {
            alarmChanceDenominator = Mathf.Max(1, Mathf.RoundToInt(alarmChanceDenominator * 0.8f));
        }
    }
}
