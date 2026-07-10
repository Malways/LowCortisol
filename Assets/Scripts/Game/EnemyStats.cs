using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 적 스탯. 생성 시 무작위 이름을 짓고, stress 는 0에서 시작해 쌓인다.
    /// maxStress 에 도달하면 광폭화(속도↑·역행)하여 현재 위치부터 시작 지점으로 돌아간다.
    /// stress 는 외부(타워 피격 등)에서 AddStress 로 올린다.
    /// </summary>
    [RequireComponent(typeof(EnemySteering2D))]
    public class EnemyStats : MonoBehaviour, ITooltipTarget
    {
        [Tooltip("생성 시 무작위로 지어지는 이름.")]
        [SerializeField] private string enemyName;

        [Tooltip("호칭. 비워 두면 \"부장\"을 사용한다. (예: 과장, 사장)")]
        [SerializeField] private string title = "부장";

        [Tooltip("이름을 표시할 TextMeshPro. (머리 위 라벨 등)")]
        [SerializeField] private TMP_Text nameLabel;

        [Tooltip("이 값에 도달하면 광폭화한다.")]
        [SerializeField] private float maxStress = 100f;

        [Tooltip("현재 스트레스. 0에서 시작.")]
        [SerializeField] private float stress = 0f;

        [Tooltip("분노 시 지급할 돈. (부장 100 / 현장관리자 500 / 이사 150 / 사장 9999)")]
        [SerializeField] private int enrageReward = 100;

        [Header("피격 연출")]
        [Tooltip("피격 시 재생할 히트 사운드.")]
        [SerializeField] private AudioClip hitSound;

        [Tooltip("히트 사운드 볼륨 (작게).")]
        [Range(0f, 1f)]
        [SerializeField] private float hitVolume = 0.15f;

        [Tooltip("피격 시 하얗게 반짝이는 시간(초).")]
        [SerializeField] private float flashDuration = 0.1f;

        [Tooltip("반짝일 색. 순백보다 살짝 낮은 흰색. (SpriteRenderer 머티리얼이 Custom/SpriteFlash 여야 보임)")]
        [SerializeField] private Color flashColor = new Color(0.85f, 0.85f, 0.85f);

        [Tooltip("유인당했을 때 스프라이트 틴트 (홀로그램에 홀린 색).")]
        [SerializeField] private Color luredTint = new Color(0f, 0.15f, 1f);

        [Tooltip("겁먹음(화재 도주) 시 어둡게 하는 정도 (0=그대로, 1=검정).")]
        [Range(0f, 1f)]
        [SerializeField] private float scaredDarken = 0.45f;

        private EnemySteering2D _steering;
        private SpriteRenderer _sr;
        private SpeechBubble2D _bubble;
        private Color _baseColor = Color.white;
        private bool _luredTintOn;
        private bool _scaredTintOn;
        private Coroutine _flash;
        private MaterialPropertyBlock _mpb;
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        private bool _enraged;

        public float Stress => stress;
        public float MaxStress => maxStress;
        public string EnemyName => enemyName;
        public string Title => title;
        public bool IsEnraged => _enraged;

        /// <summary>0~1 정규화 스트레스. 게이지 UI 등에 사용.</summary>
        public float StressRatio => maxStress > 0f ? Mathf.Clamp01(stress / maxStress) : 0f;

        /// <summary>최대 스트레스에 배율을 곱한다. (Day 비례 난이도 등)</summary>
        public void ScaleMaxStress(float multiplier)
        {
            maxStress *= multiplier;
        }

        /// <summary>분노 보상 지급 — 전역 돈에 enrageReward 만큼 추가.</summary>
        public void GiveEnrageReward()
        {
            if (GlobalGameOption.Instance != null)
                GlobalGameOption.Instance.AddMoney(enrageReward);
        }

        /// <summary>툴팁 표시용 텍스트 — 이름 + 스트레스 수치. (예: "0.00 / 100 Stress")</summary>
        public string GetTooltipText() => $"{enemyName}\n{stress:0.00} / {maxStress:0} Stress";

        // 첫 단어 후보. 2~3개를 뽑아 이어 붙인다.
        private static readonly string[] Words =
        {
            "기획", "전략", "IT", "홍보", "엔지니어링", "클러스터링", "마이그레이션", "메타버스",
            "AI", "LLM", "라이브", "소셜", "빅데이터", "NFT", "인티그레이션", "트랜스포메이션",
            "사이버", "엣지", "재정", "로지스틱", "휴리스틱", "비타스틱", "참깨스틱", "확장",
            "개발", "관리", "점검", "현장", "미디어", "솔루션", "바이럴", "무역",
            "해외", "국내", "총", "회계", "감사", "플레이스테이션", "Web3", "블록체인", "클라우드",
            "판타스틱", "리스크", "하이퍼", "로드맵", "컴페티션", "회식", "야식", "점심"
        };

        private static readonly string[] Surnames =
        {
            "김", "이", "박", "최", "정", "강", "조", "유", "권", "광", "남", "신", "서"
        };

        private void Awake()
        {
            _steering = GetComponent<EnemySteering2D>();
            _sr = GetComponent<SpriteRenderer>();
            _bubble = GetComponentInChildren<SpeechBubble2D>();
            _mpb = new MaterialPropertyBlock();
            if (_sr != null) _baseColor = _sr.color; // 원래 색 기억 (여기서 빨강 쪽으로 보간)

            // 호칭이 비어 있으면 기본값 "부장".
            string honorific = string.IsNullOrEmpty(title) ? "부장" : title;
            enemyName = GenerateName(honorific);
            gameObject.name = enemyName; // 오브젝트 이름도 함께 변경

            if (nameLabel != null)
                nameLabel.text = enemyName; // TMP 라벨에 이름 표시
        }

        /// <summary>
        /// 예) "IT메타버스로지스틱 7팀 이부장님", "강 사장님", "김 임원님"
        /// [키워드(부장만)] + [{1~4}팀(사장·임원 제외)] + 성씨 + 호칭 + "님"
        /// 사장은 "강 사장님"으로 고정. 임원은 사장처럼 키워드·팀 없이 성씨+호칭.
        /// </summary>
        private static string GenerateName(string honorific)
        {
            // 사장은 이름 고정.
            if (honorific == "사장")
                return "강 사장님";

            // 부장만 이름 앞에 키워드를 붙인다. 그 외 호칭(임원 등)은 키워드 생략.
            string firstWord = "";
            if (honorific == "부장")
            {
                // 단어 2~3개를 중복 없이 뽑아 이어 붙인다. (최소 2개)
                var sb = new StringBuilder();
                int wordCount = Random.Range(2, 4); // 2~3
                var pool = new List<string>(Words);
                for (int i = 0; i < wordCount && pool.Count > 0; i++)
                {
                    int idx = Random.Range(0, pool.Count);
                    sb.Append(pool[idx]);
                    pool.RemoveAt(idx);
                }
                firstWord = sb.ToString();
            }

            string surname = Surnames[Random.Range(0, Surnames.Length)];

            // 부분들을 공백으로 이어 붙인다. (비는 부분은 자동 생략)
            var parts = new List<string>();
            if (firstWord.Length > 0)
                parts.Add(firstWord);                       // 키워드 (부장만)
            if (honorific != "사장" && honorific != "임원")
                parts.Add($"{Random.Range(1, 5)}팀");        // 팀 번호 (사장·임원 제외)
            parts.Add($"{surname} {honorific}님");           // 성씨 + 호칭 (한 칸 띄움)

            return string.Join(" ", parts);
        }

        /// <summary>스트레스를 올린다. 비율에 따라 빨개지고, 최대치에 도달하면 광폭화. (피격 연출 포함)</summary>
        public void AddStress(float amount) => AddStressInternal(amount, playSound: true, showFlash: true);

        /// <summary>지속 스트레스용 — 히트음·번쩍임·대사 없이 스트레스만 올린다. (잔소리 빔 등)</summary>
        public void AddStressSilent(float amount) => AddStressInternal(amount, playSound: false, showFlash: false);

        /// <summary>사운드 없이 번쩍임·대사는 유지. (스피커 광역 — 사운드는 펄스당 1회만 나게)</summary>
        public void AddStressNoSound(float amount) => AddStressInternal(amount, playSound: false, showFlash: true);

        private void AddStressInternal(float amount, bool playSound, bool showFlash)
        {
            if (_enraged) return;

            stress = Mathf.Min(maxStress, stress + amount);
            UpdateStressColor(); // 누적 스트레스 붉은색 (틴트)

            if (playSound) PlayHitSound();
            if (showFlash)
            {
                TriggerHitFlash();                          // 하얗게 반짝
                if (_bubble != null) _bubble.TryShowStressLine(); // 낮은 확률 대사
            }

            if (stress >= maxStress)
                TriggerEnrage();
        }

        private void PlayHitSound()
        {
            if (hitSound == null) return;

            if (SfxManager.Instance != null)
                SfxManager.Instance.PlayOneShot(hitSound, hitVolume);
            else
                AudioSource.PlayClipAtPoint(hitSound, transform.position, hitVolume);
        }

        /// <summary>아주 잠깐 하얗게 반짝인다. (틴트와 별개 — Custom/SpriteFlash 셰이더의 _FlashAmount 사용)</summary>
        private void TriggerHitFlash()
        {
            if (_sr == null) return;
            if (_flash != null) StopCoroutine(_flash);
            _flash = StartCoroutine(HitFlashRoutine());
        }

        private IEnumerator HitFlashRoutine()
        {
            SetFlashAmount(1f);
            yield return new WaitForSeconds(flashDuration);
            SetFlashAmount(0f);
            _flash = null;
        }

        private void SetFlashAmount(float amount)
        {
            if (_sr == null) return;
            _sr.GetPropertyBlock(_mpb);
            _mpb.SetColor(FlashColorId, flashColor);
            _mpb.SetFloat(FlashAmountId, amount);
            _sr.SetPropertyBlock(_mpb);
        }

        /// <summary>누적 스트레스를 0으로 되돌리고 색을 원래대로 복원. (휴식 등)</summary>
        public void ResetStress()
        {
            if (_flash != null) { StopCoroutine(_flash); _flash = null; } // 진행 중 반짝 취소
            SetFlashAmount(0f);

            stress = 0f;
            if (_sr != null)
                _sr.color = _baseColor;
        }

        /// <summary>유인 상태 틴트 on/off. 켜면 홀린 색, 끄면 현재 스트레스 색으로 복원.</summary>
        public void SetLured(bool on)
        {
            _luredTintOn = on;
            if (on)
            {
                if (_sr != null) _sr.color = luredTint;
            }
            else
            {
                UpdateStressColor();
            }
        }

        /// <summary>겁먹음(화재 도주) 시 스프라이트를 어둡게. 끄면 현재 스트레스 색으로 복원.</summary>
        public void SetScared(bool on)
        {
            _scaredTintOn = on;
            if (on)
            {
                if (_sr != null) _sr.color = Color.Lerp(_baseColor, Color.black, scaredDarken);
            }
            else
            {
                UpdateStressColor();
            }
        }

        /// <summary>스트레스 비율에 비례해 FF0000의 절반까지 빨갛게 틴트. (만렙에서 Enrage 가 완전 빨강으로 덮음)</summary>
        private void UpdateStressColor()
        {
            if (_luredTintOn || _scaredTintOn) return; // 유인/겁먹음 중엔 그 색 유지
            if (_sr != null)
                _sr.color = Color.Lerp(_baseColor, Color.red, StressRatio * 0.5f);
        }

        private void TriggerEnrage()
        {
            _enraged = true;
            _steering.Enrage(); // 속도↑·빨강·역행 → 시작 지점으로
        }
    }
}
