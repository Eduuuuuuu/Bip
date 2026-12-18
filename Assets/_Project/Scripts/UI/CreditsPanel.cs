using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CreditsPanel : MonoBehaviour
{
    [Header("Créditos")]
    public CreditsData data;
    public TMP_Text creditsText;
    public ScrollRect scrollRect;
    public Button backButton;
    public GameObject menuPanel;
    public Button menuSelectionButton;

    [Header("Rolagem")]
    public float scrollSpeed = 34f;

    RectTransform content;
    bool readyToScroll;

    void Awake()
    {
        if (backButton == null)
        {
            Debug.LogError("CreditsPanel precisa de um botão Voltar.", this);
            enabled = false;
            return;
        }

        backButton.onClick.AddListener(VoltarAoMenu);
    }

    void OnEnable()
    {
        readyToScroll = PrepararCreditos();
    }

    void OnDestroy()
    {
        if (backButton != null)
            backButton.onClick.RemoveListener(VoltarAoMenu);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            VoltarAoMenu();
            return;
        }

        if (!readyToScroll || content == null || scrollRect == null ||
            scrollRect.viewport == null)
            return;

        float maxScroll = Mathf.Max(
            0f,
            content.rect.height - scrollRect.viewport.rect.height);
        Vector2 position = content.anchoredPosition;
        position.y = Mathf.MoveTowards(
            position.y,
            maxScroll,
            Mathf.Max(0f, scrollSpeed) * Time.unscaledDeltaTime);
        content.anchoredPosition = position;
    }

    public void Mostrar()
    {
        if (menuPanel == null)
        {
            Debug.LogError("CreditsPanel não possui referência ao painel do menu.", this);
            return;
        }

        menuPanel.SetActive(false);
        gameObject.SetActive(true);

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && backButton != null)
            eventSystem.SetSelectedGameObject(backButton.gameObject);
    }

    void VoltarAoMenu()
    {
        gameObject.SetActive(false);
        if (menuPanel != null)
            menuPanel.SetActive(true);

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && menuSelectionButton != null)
            eventSystem.SetSelectedGameObject(menuSelectionButton.gameObject);
    }

    bool PrepararCreditos()
    {
        if (data == null || data.sections == null || data.sections.Count == 0)
        {
            Debug.LogError("CreditsPanel precisa de um CreditsData com seções.", this);
            return false;
        }

        if (creditsText == null || scrollRect == null ||
            scrollRect.content == null || scrollRect.viewport == null)
        {
            Debug.LogError("CreditsPanel precisa de texto, viewport e conteúdo ligados.", this);
            return false;
        }

        StringBuilder builder = new StringBuilder();
        for (int i = 0; i < data.sections.Count; i++)
        {
            CreditsData.Section section = data.sections[i];
            if (section == null || string.IsNullOrWhiteSpace(section.title) || section.lines == null)
            {
                Debug.LogError("CreditsData contém uma seção sem título ou sem lista de linhas.", this);
                return false;
            }

            builder.Append("<color=#F04C56><b><size=115%>")
                .Append(EscaparTexto(section.title))
                .Append("</size></b></color>\n");

            for (int lineIndex = 0; lineIndex < section.lines.Count; lineIndex++)
            {
                builder.Append(EscaparTexto(section.lines[lineIndex] ?? string.Empty))
                    .Append('\n');
            }

            builder.Append('\n');
        }

        creditsText.text = builder.ToString();
        Canvas.ForceUpdateCanvases();

        content = scrollRect.content;
        RectTransform viewport = scrollRect.viewport;
        float textWidth = Mathf.Max(1f, viewport.rect.width - 64f);
        creditsText.rectTransform.sizeDelta = new Vector2(-64f, 0f);
        creditsText.ForceMeshUpdate();
        Vector2 preferredSize = creditsText.GetPreferredValues(
            creditsText.text,
            textWidth,
            0f);

        content.sizeDelta = new Vector2(
            content.sizeDelta.x,
            Mathf.Max(viewport.rect.height, preferredSize.y + 48f));
        creditsText.rectTransform.sizeDelta = new Vector2(-64f, preferredSize.y + 16f);
        creditsText.rectTransform.anchoredPosition = new Vector2(0f, -24f);

        scrollRect.velocity = Vector2.zero;
        content.anchoredPosition = Vector2.zero;
        scrollRect.verticalNormalizedPosition = 1f;
        Canvas.ForceUpdateCanvases();
        return true;
    }

    static string EscaparTexto(string value)
    {
        return value.Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }
}
