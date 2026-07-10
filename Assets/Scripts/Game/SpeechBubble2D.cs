using System.Collections;
using TMPro;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 적 머리 위 말풍선 (Canvas 없이 월드 공간 구현).
    /// interval 마다 무작위 대사를 띄우고, holdDuration 동안 유지한 뒤 페이드 아웃한다.
    /// 배경(SpriteRenderer)은 텍스트 크기에 맞춰 자동으로 늘어나고 줄어든다.
    /// 배경은 Draw Mode = Sliced(또는 Tiled) 여야 size 로 리사이즈된다.
    /// </summary>
    public class SpeechBubble2D : MonoBehaviour
    {
        [Header("참조")]
        [Tooltip("배경 스프라이트. Draw Mode 를 Sliced 로 두면 size 로 늘어난다.")]
        [SerializeField] private SpriteRenderer background;

        [Tooltip("대사를 표시할 월드 공간 TextMeshPro.")]
        [SerializeField] private TMP_Text bubbleText;

        [Header("타이밍")]
        [Tooltip("대사 등장 주기(초).")]
        [SerializeField] private float interval = 5f;

        [Tooltip("대사 유지 시간(초). 이후 페이드 아웃.")]
        [SerializeField] private float holdDuration = 2.5f;

        [Tooltip("페이드 아웃 시간(초).")]
        [SerializeField] private float fadeDuration = 0.5f;

        [Tooltip("매 주기마다 실제로 대사를 뱉을 확률 (0~1). 낮출수록 말수가 적어진다.")]
        [Range(0f, 1f)]
        [SerializeField] private float speakChance = 0.35f;

        [Header("모양")]
        [Tooltip("텍스트 주변 배경 여백(월드 단위, 좌우/상하).")]
        [SerializeField] private Vector2 padding = new Vector2(0.3f, 0.2f);

        [Header("대사")]
        [Tooltip("평상시 대사. 줄바꿈은 실제 줄바꿈(Shift+Enter)으로 입력.")]
        [TextArea]
        [SerializeField]
        private string[] lines =
        {
            "오늘 퇴근하기 전까지 이건 지적하고...",
            "이 부서는 길이 참 이상하군. \n 원래 배치가 이랬나?",
            "뭔가 길이 이상한데..",
        };

        [Tooltip("분노(광폭화) 시 대사. 비어 있으면 평상시 대사를 쓴다.")]
        [TextArea]
        [SerializeField]
        private string[] enrageLines =
        {
            "다들 지금 당장 회의실로 모여!!",
            "이런 식으로 일할 거면 다 나가!",
            "내가 신입 때는 말이야...!!",
        };

        [Header("스트레스 대사 (피격 시 낮은 확률)")]
        [Tooltip("스트레스를 받을 때 뱉는 대사. 여기에 자유롭게 적는다.")]
        [TextArea]
        [SerializeField]
        private string[] stressLines =
        {
            "으윽..",
            "시끄러워..",
            "그만 좀 해..",
            "머리가 지끈거리네..",
        };

        [Tooltip("스트레스를 받을 때 대사를 뱉을 확률 (0~1). 낮게.")]
        [Range(0f, 1f)]
        [SerializeField] private float stressSpeakChance = 0.1f;

        [Tooltip("스트레스 대사 유지 시간(초).")]
        [SerializeField] private float stressHoldDuration = 0.8f;

        // 휴식(점심) 대사 — 하드코드.
        private static readonly string[] RestLines =
        {
            "...다 먹고 살자 하는 일이지.",
            "도시락부터 먹고 생각하자..",
            "오늘은 모두랑 먹으러 갈까?",
            "아, 점심 미팅 있었지. 하..",
            "밥 먹고 오면 좀 낫겠지..",
            "거기 웨이팅 있을 텐데...",
            "반차 썼으니 슬슬 나가 볼까?",
            "오늘은 국밥이나 먹을까..",
            "..반주해도 안 걸리겠지?",
            "..됐다. 일단 먹고 생각하자.",
            "..파스타 먹을까?",
            "..걍 편의점에서 사 먹자.",
            "휴게실에서 한숨 잘까..",
            "병원 안 닫았겠지?",
        };

        // 유인당했을 때 대사 — 하드코드.
        private static readonly string[] LuredLines =
        {
            "어, 서영 씨 거기 있어요?",
            "저거 서영 씨인가?",
            "드디어 찾았네!",
            "서영 씨, 여기서 뭐해요?",
        };

        // 잔소리(Chatty) 타워에 붙잡혀 맞장구치는 대사 — 하드코드.
        private static readonly string[] ChattyLines =
        {
            "아.. 그래요?",
            "그랬구나..",
            "알겠으니까 잠깐만..",
            "진정하고..",
            "응..",
            "아아..",
            "그렇군요..?",
            "응.. 그치..",
        };

        // 벽에 닿아 속았음을 깨달을 때 대사 — 하드코드.
        private static readonly string[] FooledLines =
        {
            "뭐야, 홀로그램?!",
            "이런 게 왜 있어?!",
            "이건 또 뭐야?!",
            "진짜인 줄 알았네...",
            "마치 홀린 듯이..",
            "어? 나 방금까지..?",
            "아얏! 뭐, 뭐야?"
        };

        // 퇴근(저녁 업무 종료) 대사 — 하드코드.
        private static readonly string[] EndOfDayLines =
        {
            "아 몰라. 내일 다시 와야지..",
            "나 먼저 가볼게. 내일 봐~",
            "끝나고 치맥할 사람?",
            "다들 내일 봐~",
            "벌써 퇴근이라고?",
            "아.. 진이 다 빠지네..",
            "지금 안 뛰면 차 막힌다..",
            "드라마나 보면서 퇴근해야지..",
            "영화나 보고 갈까?",
            "아... 맥주 땡기네...",
            "야근... 해야 하나...",
            "우리 애들 픽업 해야 하는데..",
            "해방이다!"
        };

        // 겁먹음(화재경보) 대사 — 하드코드.
        private static readonly string[] ScaredLines =
        {
            "진짜 불이야?!",
            "그래도.. 혹시 모르니까..",
            "일단 나가볼게..",
            "다들 있어봐요. 보고 올게",
            "또 고장일 것 같긴 한데..",
            "오늘 점검날 아니잖아?!",
            "어디, 어디서 불 났어?!",
        };

        // 도움 요청(help) — 타워로 오는 길 대사.
        private static readonly string[] HelpApproachLines =
        {
            "왜, 무슨 일이야?",
            "어디 봐봐.",
            "왜, 도와줄까?",
            "내가 봐줄게. 줘 봐.",
        };

        // 벽에 닿아 붙잡혀 문서를 읽기 시작하는 대사.
        private static readonly string[] HelpReadLines =
        {
            "어디 보자...",
            "이걸 이렇게 짰다고?",
            "음... 이게 뭐지?",
            "잠깐, 이 부분이...",
        };

        // 붙잡혀 있는 동안 중얼거리는 짧은 대사.
        private static readonly string[] HelpMutterLines =
        {
            "음..",
            "이건 이렇게..",
            "이렇게 말고..",
            "허 참..",
            "아니지, 요런 식으로...",
        };

        // 붙잡힘이 끝나고 떠나며 하는 대사.
        private static readonly string[] HelpDoneLines =
        {
            "됐다, 다음엔 잘 해봐.",
            "앞으로는 할 수 있겠어?",
            "다음엔 잘 해봐.",
            "그래. 할 수 있구만.",
        };

        private EnemySteering2D _steering;
        private bool _wasEnraged;
        private bool _wasResting;
        private bool _wasScared;

        private void Awake()
        {
            _steering = GetComponentInParent<EnemySteering2D>();
            Hide();
        }

        private void OnEnable()
        {
            if (bubbleText == null || background == null)
                return;
            StartCoroutine(Loop());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
        }

        private void Update()
        {
            if (_steering == null) return;

            // 휴식/분노/겁먹음으로 막 전환된 순간: 현재 대사를 초기화하고 새 대사를 즉시 뱉는다.
            bool scaredStart = _steering.IsScared && !_wasScared;
            bool restStart = _steering.IsResting && !_wasResting;
            bool enrageStart = _steering.IsEnraged && !_steering.IsResting && !_steering.IsScared && !_wasEnraged;

            if (scaredStart) _wasScared = true;
            if (restStart) _wasResting = true;
            if (enrageStart) _wasEnraged = true;

            if (scaredStart || restStart || enrageStart)
            {
                StopAllCoroutines();
                Hide();                                // 기존 대사 초기화
                StartCoroutine(Loop(immediate: true)); // 지연 없이 바로 새 대사
            }
        }

        private IEnumerator Loop(bool immediate = false)
        {
            // 적들이 동시에 말하지 않도록 시작 시점을 무작위로 흩뿌린다. (분노 전환 시엔 생략)
            if (!immediate)
                yield return new WaitForSeconds(Random.Range(0f, interval));

            bool forceSpeak = immediate; // 분노 전환 첫 대사는 확률 무시하고 무조건.
            while (true)
            {
                // 이번 주기에 말할지 확률로 결정. (분노 전환 첫 회는 강제)
                if (forceSpeak || Random.value <= speakChance)
                {
                    ShowRandomLine();
                    yield return new WaitForSeconds(holdDuration);
                    yield return FadeOut();

                    // 남은 주기만큼 대기 → 대사가 interval 간격으로 등장.
                    float rest = interval - holdDuration - fadeDuration;
                    if (rest > 0f)
                        yield return new WaitForSeconds(rest);
                }
                else
                {
                    // 이번 주기는 말하지 않고 한 주기 대기.
                    yield return new WaitForSeconds(interval);
                }

                forceSpeak = false;
            }
        }

        private void ShowRandomLine()
        {
            // 우선순위: 겁먹음(화재) > 휴식(점심) > 분노 > 평상시.
            string[] pool = lines;
            if (_steering != null && _steering.IsScared)
                pool = ScaredLines;
            else if (_steering != null && _steering.IsResting)
                pool = _steering.IsEndOfDayRest ? EndOfDayLines : RestLines;
            else if (_steering != null && _steering.IsEnraged && enrageLines != null && enrageLines.Length > 0)
                pool = enrageLines;

            if (pool == null || pool.Length == 0) return;

            ShowLine(pool[Random.Range(0, pool.Length)]);
        }

        /// <summary>한 줄을 표시하고 배경을 텍스트 크기에 맞춘다.</summary>
        private void ShowLine(string line)
        {
            bubbleText.text = line;

            // 배경을 텍스트 크기 + 여백에 맞춘다. (SpriteRenderer Draw Mode = Sliced 필요)
            Vector2 textSize = bubbleText.GetPreferredValues(line);
            background.size = textSize + padding * 2f;

            SetVisible(true);
            SetAlpha(1f);
        }

        /// <summary>
        /// 스트레스를 받을 때 호출. 낮은 확률로 스트레스 대사를 짧게(stressHoldDuration) 표시한다.
        /// 휴식/분노 상태이거나 이미 대사 중이면 무시한다.
        /// </summary>
        public void TryShowStressLine()
        {
            if (bubbleText == null || background == null) return;
            if (stressLines == null || stressLines.Length == 0) return;
            if (_steering != null && (_steering.IsResting || _steering.IsEnraged)) return; // 상태 중엔 무시
            if (Random.value > stressSpeakChance) return; // 낮은 확률

            StopAllCoroutines();
            StartCoroutine(StressLineRoutine());
        }

        private IEnumerator StressLineRoutine()
        {
            ShowLine(stressLines[Random.Range(0, stressLines.Length)]);
            yield return new WaitForSeconds(stressHoldDuration);
            yield return FadeOut();
            StartCoroutine(Loop()); // 평상시 루프 재개
        }

        /// <summary>유인당했을 때 대사를 0.8초 표시.</summary>
        public void ShowLuredLine() => ShowTransientLine(LuredLines, 0.8f);

        /// <summary>잔소리에 맞장구치는 대사. (분노/휴식/겁먹음 중엔 무시)</summary>
        public void ShowChattyLine()
        {
            if (_steering != null && _steering.IsEnraged) return; // 나가는 중이면 무시
            ShowTransientLine(ChattyLines, 0.8f);
        }

        /// <summary>속았음을 깨달았을 때 대사를 표시.</summary>
        public void ShowFooledLine() => ShowTransientLine(FooledLines, 1f);

        private void ShowTransientLine(string[] pool, float hold)
        {
            if (bubbleText == null || background == null || pool == null || pool.Length == 0) return;

            StopAllCoroutines();
            StartCoroutine(TransientRoutine(pool[Random.Range(0, pool.Length)], hold));
        }

        private IEnumerator TransientRoutine(string line, float hold)
        {
            ShowLine(line);
            yield return new WaitForSeconds(hold);
            yield return FadeOut();
            StartCoroutine(Loop()); // 평상시 루프 재개
        }

        /// <summary>도움 요청으로 타워에 올 때 대사.</summary>
        public void ShowHelpLine() => ShowTransientLine(HelpApproachLines, 0.8f);

        /// <summary>붙잡힘 시퀀스: 읽기 대사 → dur 동안 중얼거림 → 마무리 대사 → 평상시 재개.</summary>
        public void PlayHelpStunSequence(float dur)
        {
            if (bubbleText == null || background == null) return;
            StopAllCoroutines();
            StartCoroutine(HelpStunRoutine(dur));
        }

        private IEnumerator HelpStunRoutine(float dur)
        {
            float elapsed = 0f;

            // 1) 문서 읽기 시작 대사.
            ShowLine(HelpReadLines[Random.Range(0, HelpReadLines.Length)]);
            yield return new WaitForSeconds(1.2f);
            yield return FadeOut();
            elapsed += 1.2f + fadeDuration;

            // 2) 중간중간 빠르게 나타났다 사라지는 중얼거림 (끝 1초 전까지).
            while (elapsed < dur - 1f)
            {
                float gap = Random.Range(0.3f, 0.7f);
                yield return new WaitForSeconds(gap);
                elapsed += gap;
                if (elapsed >= dur - 1f) break;

                ShowLine(HelpMutterLines[Random.Range(0, HelpMutterLines.Length)]);
                yield return new WaitForSeconds(0.4f);
                yield return FadeOut();
                elapsed += 0.4f + fadeDuration;
            }

            // 3) 붙잡힘이 풀리며 마무리 대사.
            ShowLine(HelpDoneLines[Random.Range(0, HelpDoneLines.Length)]);
            yield return new WaitForSeconds(1f);
            yield return FadeOut();
            StartCoroutine(Loop()); // 평상시 재개
        }

        private IEnumerator FadeOut()
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                SetAlpha(Mathf.Clamp01(1f - t / fadeDuration));
                yield return null;
            }
            Hide();
        }

        /// <summary>배경과 텍스트의 알파를 함께 설정.</summary>
        private void SetAlpha(float a)
        {
            if (background != null)
            {
                Color c = background.color;
                c.a = a;
                background.color = c;
            }
            if (bubbleText != null)
                bubbleText.alpha = a;
        }

        private void Hide()
        {
            SetAlpha(0f);
            SetVisible(false);
        }

        /// <summary>렌더러만 켜고 끈다. (오브젝트를 비활성화하지 않아 코루틴 교착이 없다.)</summary>
        private void SetVisible(bool visible)
        {
            if (background != null) background.enabled = visible;
            if (bubbleText != null) bubbleText.enabled = visible;
        }
    }
}
