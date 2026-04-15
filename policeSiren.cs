using UnityEngine;
using UnityEngine.Rendering.Universal; // spotlight için gerekli

public class policeSiren : MonoBehaviour
{
    public SpriteRenderer redSprite;
    public SpriteRenderer blueSprite;
    public Light2D spotlight; // 2D spotlight ekledik
    public float pulseSpeed = 20f; // pulse hýzý

    private bool redActive = true;
    private float alpha = 0f;
    private bool increasing = true;

    void Start()
    {
        SetColor(redSprite, Color.red);
        SetColor(blueSprite, Color.blue);

        SetAlpha(redSprite, 0f);
        SetAlpha(blueSprite, 0f);

        redSprite.gameObject.SetActive(true);
        blueSprite.gameObject.SetActive(false);

        // Spotlight baþlangýç rengi
        if (spotlight != null)
            spotlight.color = Color.red;
    }

    void Update()
    {
        // Pulse mantýðý
        if (increasing)
        {
            alpha += Time.deltaTime * pulseSpeed * 0.5f;
            if (alpha >= 0.5f)
            {
                alpha = 0.5f;
                increasing = false;
            }
        }
        else
        {
            alpha -= Time.deltaTime * pulseSpeed * 0.5f;
            if (alpha <= 0f)
            {
                alpha = 0f;
                increasing = true;

                // Geçiþ anýnda renk deðiþtiriyoruz
                redActive = !redActive;
            }
        }

        // Renk ve visibility ayarý
        if (redActive)
        {
            redSprite.gameObject.SetActive(true);
            SetAlpha(redSprite, alpha);

            blueSprite.gameObject.SetActive(false);
            SetAlpha(blueSprite, 0f);

            if (spotlight != null)
                spotlight.color = Color.red;
        }
        else
        {
            blueSprite.gameObject.SetActive(true);
            SetAlpha(blueSprite, alpha);

            redSprite.gameObject.SetActive(false);
            SetAlpha(redSprite, 0f);

            if (spotlight != null)
                spotlight.color = Color.blue;
        }
    }

    void SetAlpha(SpriteRenderer sr, float a)
    {
        Color c = sr.color;
        c.a = a;
        sr.color = c;
    }

    void SetColor(SpriteRenderer sr, Color color)
    {
        Color c = color;
        c.a = sr.color.a;
        sr.color = c;
    }
}
