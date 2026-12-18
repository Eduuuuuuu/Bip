using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButtonHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    const int GlowTextureWidth = 256;
    const int GlowTextureHeight = 64;

    [Header("Brilho ao focar")]
    public Image glowImage;
    public Color glowColor = new Color(1f, 0.62f, 0.22f, 0.5f);

    static Sprite sharedGlowSprite;
    bool pointerIsOver;

    void Awake()
    {
        if (glowImage == null)
        {
            Debug.LogError("MenuButtonHover precisa de uma Image para o brilho.", this);
            enabled = false;
            return;
        }

        glowImage.sprite = GetGlowSprite();
        glowImage.color = glowColor;
        glowImage.type = Image.Type.Simple;
        glowImage.raycastTarget = false;
        AtualizarBrilho();
    }

    void OnDisable()
    {
        pointerIsOver = false;
        if (glowImage != null)
            glowImage.enabled = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerIsOver = true;
        AtualizarBrilho();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerIsOver = false;
        AtualizarBrilho();
    }

    void AtualizarBrilho()
    {
        if (glowImage != null)
            glowImage.enabled = pointerIsOver;
    }

    static Sprite GetGlowSprite()
    {
        if (sharedGlowSprite != null)
            return sharedGlowSprite;

        Texture2D texture = new Texture2D(
            GlowTextureWidth,
            GlowTextureHeight,
            TextureFormat.RGBA32,
            false);
        texture.name = "MenuHoverGlowTexture";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[GlowTextureWidth * GlowTextureHeight];
        for (int y = 0; y < GlowTextureHeight; y++)
        {
            float normalizedY = y / (float)(GlowTextureHeight - 1) * 2f - 1f;
            for (int x = 0; x < GlowTextureWidth; x++)
            {
                float normalizedX = x / (float)(GlowTextureWidth - 1) * 2f - 1f;
                float alpha = Mathf.Exp(
                    -(normalizedX * normalizedX * 2.8f +
                      normalizedY * normalizedY * 5.2f)) * 0.82f;
                pixels[y * GlowTextureWidth + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        sharedGlowSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, GlowTextureWidth, GlowTextureHeight),
            new Vector2(0.5f, 0.5f),
            100f);
        sharedGlowSprite.name = "MenuHoverGlow";
        return sharedGlowSprite;
    }
}
