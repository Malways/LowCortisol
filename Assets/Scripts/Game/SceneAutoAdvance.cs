using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>
    /// 이 컴포넌트가 로드(활성화)되면 지정 시간 뒤 특정 씬으로 자동 전환한다.
    /// (스플래시·오프닝·엔딩 등에서 사용)
    /// </summary>
    public class SceneAutoAdvance : MonoBehaviour
    {
        [Tooltip("전환까지 대기 시간(초).")]
        [SerializeField] private float delay = 5f;

        [Tooltip("이동할 씬 이름 (Build Settings 에 등록되어 있어야 함).")]
        [SerializeField] private string nextScene;

        private void Start()
        {
            StartCoroutine(AdvanceRoutine());
        }

        private IEnumerator AdvanceRoutine()
        {
            // 정지(timeScale=0) 상태여도 진행되도록 실시간 대기.
            yield return new WaitForSecondsRealtime(delay);

            if (!string.IsNullOrEmpty(nextScene))
            {
                Time.timeScale = 1f; // 다음 씬을 위해 원복
                SceneManager.LoadScene(nextScene);
            }
            else
            {
                Debug.LogWarning("[SceneAutoAdvance] nextScene 이 비어 있습니다.", this);
            }
        }
    }
}
