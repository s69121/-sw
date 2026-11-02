using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 골드 데이터 관리 + 인벤토리 상단 우측 골드 표시
public class GoldManager : MonoBehaviour
{
    private static GoldManager instance;
    public static GoldManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<GoldManager>();
                // 씬에 GoldManager가 없으면 자동 생성
                if (instance == null) instance = new GameObject("GoldManager").AddComponent<GoldManager>();
            }
            return instance;
        }
    }

    [Header("골드")]
    [SerializeField] private int startGold = 300;
    public int Gold { get; private set; }

    [Header("UI (둘 다 비우면 인벤토리 오른쪽 위에 자동 생성)")]
    public TMP_Text goldTextTMP;
    public Text goldText;
    [Tooltip("자동 생성 시 기준이 될 인벤토리 RectTransform (비우면 'Scroll View' 오브젝트)")]
    public RectTransform inventoryRect;
    public string format = "{0} G";

    public event Action<int> OnGoldChanged;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
        Gold = startGold;
    }

    private void Start()
    {
        if (goldTextTMP == null && goldText == null) CreateGoldText();
        RefreshUI();
    }

    public bool HasGold(int amount) => Gold >= amount;

    public void AddGold(int amount)
    {
        if (amount <= 0) return;
        Gold += amount;
        RefreshUI();
    }

    // 골드가 충분하면 차감하고 true, 부족하면 false (차감 안 함)
    public bool UseGold(int amount)
    {
        if (amount < 0) return false;
        if (Gold < amount)
        {
            Debug.Log($"골드가 부족합니다! (필요 {amount}G / 보유 {Gold}G)");
            return false;
        }
        Gold -= amount;
        RefreshUI();
        return true;
    }

    private void RefreshUI()
    {
        string s = string.Format(format, Gold);
        if (goldTextTMP != null) goldTextTMP.text = s;
        if (goldText != null) goldText.text = s;
        OnGoldChanged?.Invoke(Gold);
    }

    private void CreateGoldText()
    {
        if (inventoryRect == null)
        {
            GameObject sv = GameObject.Find("Scroll View");
            if (sv != null) inventoryRect = sv.GetComponent<RectTransform>();
        }
        if (inventoryRect == null)
        {
            Debug.LogWarning("GoldManager: 골드 UI를 붙일 'Scroll View'를 찾지 못했습니다. goldText를 직접 연결하세요.");
            return;
        }

        goldText = UIFactory.CreateText(inventoryRect, "GoldText", 20, TextAnchor.LowerRight, new Color(1f, 0.85f, 0.2f));
        goldText.fontStyle = FontStyle.Bold;
        RectTransform rt = goldText.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f); // 인벤토리 오른쪽 위
        rt.pivot = new Vector2(1f, 0f);                    // 인벤토리 바로 위에 붙음
        rt.anchoredPosition = new Vector2(-4f, 4f);
        rt.sizeDelta = new Vector2(200f, 28f);
    }
}
