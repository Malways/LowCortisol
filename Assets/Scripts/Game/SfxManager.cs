using UnityEngine;

namespace Game
{
    /// <summary>
    /// 원샷 효과음을 재생하는 공유 AudioSource. 적마다 AudioSource 를 두지 않고 이 하나를 함께 쓴다.
    /// 카메라나 매니저 오브젝트에 하나만 두면 된다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SfxManager : MonoBehaviour
    {
        public static SfxManager Instance { get; private set; }

        private AudioSource _source;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _source = GetComponent<AudioSource>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>클립을 원샷으로 재생. (여러 소리가 겹쳐도 잘리지 않음)</summary>
        public void PlayOneShot(AudioClip clip, float volume = 1f)
        {
            if (clip != null && _source != null)
                _source.PlayOneShot(clip, volume);
        }
    }
}
