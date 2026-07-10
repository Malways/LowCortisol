using UnityEngine;

namespace Game
{
    /// <summary>
    /// 메인 카메라에 부착. 화면 안에 스피커 타워가 있으면 노래를 재생하고,
    /// 타워가 화면 중앙에 가까울수록 볼륨을 높인다(최대 maxVolume). 화면 밖이면 0.
    /// 여러 타워가 보이면 그중 가장 큰 볼륨을 사용한다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [RequireComponent(typeof(AudioSource))]
    public class CameraSpeakerAudio : MonoBehaviour
    {
        [Tooltip("스피커 타워가 보일 때 재생할 노래.")]
        [SerializeField] private AudioClip song;

        [Tooltip("화면 중앙에서의 최대 볼륨.")]
        [Range(0f, 1f)]
        [SerializeField] private float maxVolume = 0.5f;

        private Camera _cam;
        private AudioSource _audio;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _audio = GetComponent<AudioSource>();

            _audio.clip = song;
            _audio.loop = true;
            _audio.playOnAwake = false;
            _audio.volume = 0f;
            if (song != null)
                _audio.Play(); // 계속 재생하되 볼륨으로 제어 (화면 밖이면 0)
        }

        private void Update()
        {
            float target = 0f;

            // 보이는 타워 중 가장 큰 볼륨을 채택.
            foreach (SpeakerTower2D tower in SpeakerTower2D.All)
            {
                if (tower == null) continue;

                Vector3 vp = _cam.WorldToViewportPoint(tower.transform.position);
                if (vp.z <= 0f) continue;                                  // 카메라 뒤
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f)      // 화면 밖 → 0
                    continue;

                // 중앙(0.5,0.5)에서 멀어질수록 감소. 중앙 = maxVolume, 가장자리 = 0.
                Vector2 fromCenter = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
                float t = Mathf.Clamp01(fromCenter.magnitude / 0.5f);
                float vol = maxVolume * (1f - t);

                if (vol > target) target = vol;
            }

            _audio.volume = target;
        }
    }
}
