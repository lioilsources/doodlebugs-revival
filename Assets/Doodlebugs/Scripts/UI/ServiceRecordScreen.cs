using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The pilot's service record (Prompts/38): rank with progress to the next,
/// lifetime statistics, and the medal grid. Its own class on the MenuCanvas
/// (ROADMAP §3.9, GameHUD stops growing); opened from the medal button in the
/// hangar top bar and on Home. Rebuilt on every open - the numbers change
/// between rounds and the build is cheap.
/// </summary>
public class ServiceRecordScreen : MonoBehaviour
{
    public static ServiceRecordScreen Instance { get; private set; }

    public static bool IsOpen => Instance != null && Instance._panel != null && Instance._panel.activeSelf;

    /// <summary>True when an award arrived that the player has not looked at
    /// yet (the medal buttons show a dot). Session-only on purpose.</summary>
    public static bool HasUnseen { get; private set; }

    public static event System.Action UnseenChanged;

    /// <summary>An award arrived: show the dot. Raised on every award, not
    /// only the first, so listeners also pick up a new rank insignia.</summary>
    public static void MarkUnseen()
    {
        HasUnseen = true;
        UnseenChanged?.Invoke();
    }

    private GameObject _panel;
    private RectTransform _card;
    private Text _detail;

    public static ServiceRecordScreen Create()
    {
        var mc = MenuCanvas.Instance ?? MenuCanvas.Create();
        var go = new GameObject("ServiceRecordScreen");
        go.transform.SetParent(mc.Root, false);
        UiKit.Stretch(go);
        return go.AddComponent<ServiceRecordScreen>();
    }

    private void Awake()
    {
        Instance = this;
        UiTheme.Changed += OnThemeChanged;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        UiTheme.Changed -= OnThemeChanged;
    }

    private void OnThemeChanged(UiThemeDef _)
    {
        if (_panel == null) return;
        bool open = _panel.activeSelf;
        Destroy(_panel);
        _panel = null;
        if (open) Show(false);
    }

    public void Open() => Show(true);

    private void Show(bool animate)
    {
        if (_panel != null) Destroy(_panel);
        Build();
        transform.SetAsLastSibling();
        _panel.SetActive(true);
        if (!animate) return;
        UiTween.Scale(_card, Vector3.one * 0.92f, Vector3.one, 0.22f);
        SfxManager.PlayTick();
        var record = PlayerProfile.Current.record;
        Telemetry.Log("service_record_open", ("rank", record.rank), ("medals", record.medals.Count));
        if (HasUnseen)
        {
            HasUnseen = false;
            UnseenChanged?.Invoke();
        }
    }

    public void Close()
    {
        if (_panel != null) _panel.SetActive(false);
        SfxManager.PlayTick();
    }

    // --- layout (MenuCanvas 800x400; card 760x372) ----------------------------------

    private const float CardW = 760f, CardH = 372f, LeftW = 300f;

    private void Build()
    {
        var data = PlayerProfile.Current;

        _panel = new GameObject("Panel");
        _panel.transform.SetParent(transform, false);
        UiKit.Stretch(_panel);
        var dim = _panel.AddComponent<Image>();
        dim.color = UiTheme.WithAlpha(UiTheme.Active.VeilBottom, 0.85f);   // swallows touches

        var card = Ui.Card(_panel.transform, "Card", UiTheme.Paper);
        _card = card.Root;
        Ui.Place(card.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardW, CardH));
        var face = card.Face.transform;

        var title = Ui.Text(face, "Title", Loc.T("record.title"), UiTheme.Display, UiTheme.SizeTitle, UiTheme.Ink);
        Ui.TopBand(title.rectTransform, 10f, 40f, 20f, 160f);
        FitOneLine(title);

        var close = Ui.BigButton(face, "Close", Loc.T("common.close"), UiTheme.Confirm, Close);
        close.Label.fontSize = 20;
        Ui.Place(close.Panel.Root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -8f), new Vector2(130f, 48f));

        BuildRank(face, data);
        BuildStats(face, data.stats);
        BuildMedals(face, data);
        UiAudit.Check(_panel.transform);
    }

    private static void FitOneLine(Text t)
    {
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = UiTheme.MinText;
        t.resizeTextMaxSize = t.fontSize;
    }

    private void BuildRank(Transform face, PlayerProfile.Data data)
    {
        int points = data.record.points;
        int rank = ServiceRecord.RankFor(points);

        var insignia = Ui.Sprite(face, "Insignia", UiSprites.RankInsignia(rank));
        insignia.color = UiTheme.Ink;
        Ui.Place(insignia.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -58f), new Vector2(52f, 52f));

        const float textLeft = 20f + 52f + 10f;
        var rankName = Ui.Text(face, "Rank", Loc.Upper(ServiceRecord.RankName(rank)), UiTheme.Display, 24, UiTheme.Ink);
        Ui.TopBand(rankName.rectTransform, 58f, 34f, textLeft, CardW - 20f - LeftW);
        FitOneLine(rankName);

        var pts = Ui.Text(face, "Points", Loc.F("record.points", points), UiTheme.Label, 14, UiTheme.TextDim);
        Ui.TopBand(pts.rectTransform, 92f, 20f, textLeft, CardW - 20f - LeftW);
        FitOneLine(pts);

        var bar = Ui.Bar(face, "Progress", ServiceRecord.RankProgress(points), UiTheme.BarFill, UiTheme.PaperDim);
        Ui.TopBand(bar.transform.parent as RectTransform, 116f, 12f, 20f, CardW - 20f - LeftW);

        string next = rank >= ServiceRecord.RankCount - 1
            ? Loc.T("record.top_rank")
            : Loc.F("record.next_rank", Loc.Upper(ServiceRecord.RankName(rank + 1)), ServiceRecord.RankThresholds[rank + 1]);
        var nextText = Ui.Text(face, "Next", next, UiTheme.Body, 13, UiTheme.TextDim);
        Ui.TopBand(nextText.rectTransform, 132f, 20f, 20f, CardW - 20f - LeftW);
        FitOneLine(nextText);
    }

    private static void BuildStats(Transform face, PlayerProfile.Stats s)
    {
        float kd = s.deaths > 0 ? s.kills / (float)s.deaths : s.kills;
        int hours = Mathf.FloorToInt(s.playSeconds / 3600f);
        int minutes = Mathf.FloorToInt(s.playSeconds % 3600f / 60f);
        (string key, string value)[] rows =
        {
            ("record.stat.kills", s.kills.ToString(Loc.Culture)),
            ("record.stat.deaths", s.deaths.ToString(Loc.Culture)),
            ("record.stat.kd", kd.ToString("0.00", Loc.Culture)),
            ("record.stat.rounds", s.rounds.ToString(Loc.Culture)),
            ("record.stat.wins", s.roundsWon.ToString(Loc.Culture)),
            ("record.stat.runs", s.runsWon.ToString(Loc.Culture)),
            ("record.stat.streak", s.bestStreak.ToString(Loc.Culture)),
            ("record.stat.party", s.lanRounds.ToString(Loc.Culture)),
            ("record.stat.time", Loc.F("record.time", hours, minutes.ToString("00"))),
        };

        const float top = 160f, rowH = 21f;
        for (int i = 0; i < rows.Length; i++)
        {
            float y = top + i * rowH;
            var label = Ui.Text(face, "Stat_" + i, Loc.T(rows[i].key), UiTheme.Body, 14, UiTheme.TextDim);
            Ui.TopBand(label.rectTransform, y, rowH, 20f, CardW - LeftW + 84f);
            FitOneLine(label);
            var value = Ui.Text(face, "Value_" + i, rows[i].value, UiTheme.BodyStrong, 14, UiTheme.Ink, TextAnchor.MiddleRight);
            Ui.TopBand(value.rectTransform, y, rowH, LeftW - 80f, CardW - 20f - LeftW);
            FitOneLine(value);
        }
    }

    private void BuildMedals(Transform face, PlayerProfile.Data data)
    {
        const float left = LeftW + 20f, right = 16f, top = 62f, gap = 8f;
        const int cols = 5;
        float cellW = (CardW - left - right - gap * (cols - 1)) / cols;
        const float cellH = 108f;

        var medals = ServiceRecord.Medals;
        for (int i = 0; i < medals.Length; i++)
        {
            var m = medals[i];
            int cls = ServiceRecord.StoredClass(data, m.Key);
            int col = i % cols, row = i / cols;

            var cell = Ui.Card(face, "Medal_" + m.Key, cls > 0 ? UiTheme.Paper : UiTheme.PaperDim, UiTheme.RadiusButton, cls > 0 ? 4f : 2f);
            Ui.Place(cell.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left + col * (cellW + gap), -(top + row * (cellH + gap))), new Vector2(cellW, cellH));
            var cf = cell.Face.transform;

            var icon = Ui.Sprite(cf, "Icon", UiSprites.Medal);
            icon.color = ServiceRecord.ClassColor(cls, m.Classes);
            Ui.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(46f, 46f));

            var name = Ui.Text(cf, "Name", Loc.Upper(ServiceRecord.MedalName(m)), UiTheme.Label, 12,
                cls > 0 ? UiTheme.Ink : UiTheme.TextDim, TextAnchor.MiddleCenter);
            Ui.BottomBand(name.rectTransform, 20f, 32f, 4f, 4f);
            FitOneLine(name);

            var klass = Ui.Text(cf, "Class", ServiceRecord.ClassName(cls, m.Classes), UiTheme.Body, 12,
                UiTheme.TextDim, TextAnchor.MiddleCenter);
            Ui.BottomBand(klass.rectTransform, 3f, 17f, 4f, 4f);
            FitOneLine(klass);

            var captured = m;
            Ui.Press(cell.Face, () => ShowDetail(captured));
        }

        _detail = Ui.Text(face, "Detail", Loc.T("record.tap_hint"), UiTheme.Body, 14, UiTheme.TextDim, TextAnchor.UpperLeft);
        Ui.TopBand(_detail.rectTransform, top + 2f * cellH + gap + 10f, 64f, left, right);
        FitOneLine(_detail);
    }

    private void ShowDetail(ServiceRecord.Medal m)
    {
        var data = PlayerProfile.Current;
        int cls = ServiceRecord.StoredClass(data, m.Key);
        int target = m.NextThreshold(cls);
        int progress = Mathf.Min(m.Progress(data), target);
        string line = ServiceRecord.MedalDescription(m, target);
        if (cls < m.Classes)
            line += "  " + Loc.F("record.progress", m.Display(progress), m.Display(target));
        else
            line += "  " + Loc.T("record.complete");
        _detail.text = Loc.Upper(ServiceRecord.MedalName(m)) + "\n" + line;
        _detail.color = UiTheme.Ink;
        SfxManager.Haptic(HapticKind.Light);
    }
}

