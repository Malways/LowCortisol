using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Image))]
public class OpeningSceneRenderer : MonoBehaviour
{
    [Header("Image Cycling")]
    [SerializeField] private Image image;
    [SerializeField] private Sprite[] sprites;
    [SerializeField] private float switchInterval = 1f;
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private string nextSceneName;
    [SerializeField] private float autoLoadDelay = 6f;

    [Header("Text Cycling (Optional)")]
    [SerializeField] private bool enableTextCycling;
    [SerializeField] private TextMeshProUGUI targetText;
    [SerializeField] private string[] texts;
    [SerializeField] private float charInterval = 0.05f;

    void Start()
    {
        if (image == null)
        {
            image = GetComponent<Image>();
        }

        if (sprites.Length > 0)
        {
            SetImageAlpha(0f);
            StartCoroutine(SpriteRoutine());
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    private IEnumerator SpriteRoutine()
    {
        for (int i = 0; i < sprites.Length; i++)
        {
            image.sprite = sprites[i];
            yield return StartCoroutine(FadeImage(0f, 1f, fadeDuration));

            if (enableTextCycling && targetText != null && i < texts.Length)
            {
                StartCoroutine(TypeText(texts[i]));
            }

            yield return new WaitForSeconds(switchInterval);

            if (i < sprites.Length - 1)
            {
                yield return StartCoroutine(FadeImage(1f, 0f, fadeDuration));
            }
        }

        yield return new WaitForSeconds(autoLoadDelay);
        SceneManager.LoadScene(nextSceneName);
    }

    private IEnumerator FadeImage(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            SetImageAlpha(Mathf.Lerp(from, to, elapsed / duration));
            yield return null;
        }
        SetImageAlpha(to);
    }

    private void SetImageAlpha(float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    private IEnumerator TypeText(string text)
    {
        string displayText = text.Replace("\\n", "\n");
        targetText.text = displayText;
        targetText.maxVisibleCharacters = 0;

        for (int i = 0; i <= displayText.Length; i++)
        {
            targetText.maxVisibleCharacters = i;
            yield return new WaitForSeconds(charInterval);
        }
    }
}
