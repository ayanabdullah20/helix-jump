using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The ball skins shop on the start screen.
public class ShopController : MonoBehaviour
{
    public GameObject shopPanel;
    public Transform card;
    public Button openButton;
    public Button closeButton;
    public Transform grid;
    [Tooltip("Disabled tile copied once per skin.")]
    public GameObject tileTemplate;
    public TMP_Text shopCoinsText;
    public TMP_Text menuCoinsText;
    public TMP_Text messageText;
    [Tooltip("The ball on the start screen, recoloured to the chosen skin.")]
    public Renderer previewBall;

    public Color selectedTint = new Color(0.65f, 1f, 0.55f);
    public Color ownedTint = Color.white;
    public Color lockedTint = new Color(0.78f, 0.78f, 0.78f);

    class Tile { public Image bg; public GameObject check, coin; public TMP_Text status; }
    readonly List<Tile> tiles = new List<Tile>();
    Coroutine message;

    void Awake()
    {
        if (!previewBall)
        {
            var ball = GameObject.Find("PlayerBall");
            if (ball) previewBall = ball.GetComponent<Renderer>();
        }
        Skins.ApplyTo(previewBall);

        tileTemplate.SetActive(false);
        for (int i = 0; i < Skins.All.Length; i++)
        {
            var go = Instantiate(tileTemplate, grid);
            go.name = "Skin " + Skins.All[i].name;
            go.SetActive(true);
            var t = new Tile
            {
                bg = go.GetComponent<Image>(),
                check = go.transform.Find("Check").gameObject,
                coin = go.transform.Find("Price/Coin").gameObject,
                status = go.transform.Find("Price/Text").GetComponent<TMP_Text>(),
            };
            go.transform.Find("Ball").GetComponent<Image>().color = Skins.All[i].color;
            go.transform.Find("Name").GetComponent<TMP_Text>().text = Skins.All[i].name;
            int index = i;
            go.GetComponent<Button>().onClick.AddListener(() => OnTile(index));
            tiles.Add(t);
        }

        openButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        shopPanel.SetActive(false);
        Refresh();
    }

    public void Open()
    {
        Refresh();
        if (messageText) messageText.text = "";
        shopPanel.SetActive(true);
        StartCoroutine(Pop(card, FitScale()));
    }

    // Shrinks the card on short screens (tablets, landscape windows) so the banner and Back button stay visible.
    float FitScale()
    {
        var panelRect = ((RectTransform)shopPanel.transform).rect;
        var cardRect = (RectTransform)card;
        float neededHeight = cardRect.sizeDelta.y + 260f; // card plus the banner above it and a margin
        float neededWidth = cardRect.sizeDelta.x + 40f;
        return Mathf.Min(1f, panelRect.height / neededHeight, panelRect.width / neededWidth);
    }

    public void Close() => shopPanel.SetActive(false);

    void OnTile(int i)
    {
        if (!Skins.IsOwned(i))
        {
            if (!Skins.TryBuy(i))
            {
                ShowMessage("Need " + (Skins.All[i].price - Skins.Coins) + " more coins");
                return;
            }
            ShowMessage(Skins.All[i].name + " unlocked!");
        }
        Skins.Select(i);
        Skins.ApplyTo(previewBall);
        Refresh();
    }

    public void Refresh()
    {
        string coins = Skins.Coins.ToString();
        if (shopCoinsText) shopCoinsText.text = coins;
        if (menuCoinsText) menuCoinsText.text = coins;
        int selected = Skins.Selected;
        for (int i = 0; i < tiles.Count; i++)
        {
            var t = tiles[i];
            bool owned = Skins.IsOwned(i);
            t.bg.color = i == selected ? selectedTint : owned ? ownedTint : lockedTint;
            t.check.SetActive(i == selected);
            t.coin.SetActive(!owned);
            t.status.text = i == selected ? "Selected" : owned ? "Use" : Skins.All[i].price.ToString();
        }
    }

    void ShowMessage(string text)
    {
        if (!messageText) return;
        if (message != null) StopCoroutine(message);
        message = StartCoroutine(Message(text));
    }

    IEnumerator Message(string text)
    {
        messageText.text = text;
        yield return new WaitForSecondsRealtime(1.6f);
        messageText.text = "";
    }

    static IEnumerator Pop(Transform t, float scale)
    {
        if (!t) yield break;
        for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.3f)
        {
            t.localScale = Vector3.one * (scale * Ease.OutBack(k));
            yield return null;
        }
        t.localScale = Vector3.one * scale;
    }
}
