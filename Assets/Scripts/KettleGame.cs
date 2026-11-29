using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;

// Runs the whole game: builds the UI, loads levels, handles clicks, checks tea flow.
// It creates itself automatically when any scene starts, so no scene setup is needed.
public class KettleGame : MonoBehaviour {
    const float SPACING = 1.06f;    // Distance between tile centers
    const float BOARD_Y = -0.35f;   // Board sits a little low to leave room for the customer box

    static readonly Color Cream = new Color32(246, 236, 218, 255);
    static readonly Color Ink = new Color32(74, 50, 36, 255);
    static readonly Color Wood = new Color32(150, 104, 70, 255);
    static readonly Color PanelColor = new Color32(255, 250, 240, 240);
    static readonly Color ButtonColor = new Color32(201, 122, 44, 255);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        if (FindObjectOfType<KettleGame>() == null) {
            new GameObject("KettleGame").AddComponent<KettleGame>();
        }
    }

    enum State { Title, Playing, Solved, Finished }
    State state = State.Title;

    int levelIndex;
    PipeTile[,] grid;
    int cols, rows;
    int[,] startRotations;
    Stack<KeyValuePair<PipeTile, int>> undo = new Stack<KeyValuePair<PipeTile, int>>();
    int moves;

    Transform board;
    Camera cam;
    AudioSource audioSrc;
    Font font;

    GameObject titlePanel, hud, winPanel, endPanel;
    Text orderText, customerText, dialogueText, movesText, winText;
    Text nextButtonLabel;

    static readonly int[] DIRS = { PipeTile.N, PipeTile.E, PipeTile.S, PipeTile.W };
    static readonly int[] DX = { 0, 1, 0, -1 };
    static readonly int[] DY = { -1, 0, 1, 0 };

    void Awake() {
        cam = Camera.main;
        if (cam == null) {
            cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Cream;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.transform.rotation = Quaternion.identity;

        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;

#if UNITY_2022_2_OR_NEWER
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif

        BuildUI();
        ShowTitle();
    }

    // ---------------- Input ----------------

    void Update() {
        if (state != State.Playing) return;

        if (Input.GetKeyDown(KeyCode.Z)) { Undo(); return; }
        if (Input.GetKeyDown(KeyCode.R)) { ResetLevel(); return; }

        bool left = Input.GetMouseButtonDown(0);
        bool right = Input.GetMouseButtonDown(1);
        if (!left && !right) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Vector3 world = cam.ScreenToWorldPoint(Input.mousePosition);
        PipeTile t = TileAt(world);
        if (t == null || !t.CanRotate) return;

        Turn(t, left ? 1 : -1, true);
    }

    void LateUpdate() {
        // Keep the board framed if the browser window changes size
        if (grid != null && (state == State.Playing || state == State.Solved)) FitCamera();
    }

    PipeTile TileAt(Vector3 world) {
        float fx = world.x / SPACING + (cols - 1) / 2f;
        float fy = -(world.y - BOARD_Y) / SPACING + (rows - 1) / 2f;
        int c = Mathf.RoundToInt(fx);
        int r = Mathf.RoundToInt(fy);
        if (c < 0 || c >= cols || r < 0 || r >= rows) return null;
        if (Mathf.Abs(fx - c) > 0.48f || Mathf.Abs(fy - r) > 0.48f) return null;
        return grid[c, r];
    }

    // ---------------- Game actions ----------------

    void Turn(PipeTile t, int dir, bool record) {
        t.Turn(dir);
        if (record) {
            undo.Push(new KeyValuePair<PipeTile, int>(t, dir));
            moves++;
        }
        audioSrc.PlayOneShot(SoundFX.Click, 0.6f);
        UpdateFlow(true);
    }

    void Undo() {
        if (state != State.Playing || undo.Count == 0) return;
        KeyValuePair<PipeTile, int> last = undo.Pop();
        moves--;
        Turn(last.Key, -last.Value, false);
    }

    void ResetLevel() {
        if (state != State.Playing) return;
        ForEachTile(t => t.SetRotation(startRotations[t.x, t.y], true));
        undo.Clear();
        moves = 0;
        UpdateFlow(false);
    }

    void LoadLevel(int index) {
        levelIndex = index;
        if (board != null) Destroy(board.gameObject);
        board = new GameObject("Board").transform;

        LevelInfo level = LevelData.Levels[index];
        rows = level.rows.Length;
        string[][] cells = new string[rows][];
        for (int r = 0; r < rows; r++) {
            cells[r] = level.rows[r].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        }
        cols = cells[0].Length;
        grid = new PipeTile[cols, rows];
        startRotations = new int[cols, rows];

        // Wooden board behind the tiles
        GameObject back = new GameObject("Backdrop");
        back.transform.SetParent(board, false);
        SpriteRenderer backSR = back.AddComponent<SpriteRenderer>();
        backSR.sprite = TileArt.Square();
        backSR.color = Wood;
        backSR.sortingOrder = -1;
        back.transform.localPosition = new Vector3(0, BOARD_Y, 0);
        back.transform.localScale = new Vector3(cols * SPACING + 0.3f, rows * SPACING + 0.3f, 1f);

        for (int r = 0; r < rows; r++) {
            for (int c = 0; c < cols; c++) {
                string code = cells[r][c];
                if (code[0] == '.') continue;

                TileKind kind;
                bool locked;
                ParseCode(code[0], out kind, out locked);
                int rot = code[1] - '0';

                GameObject go = new GameObject("Tile " + c + "," + r);
                go.transform.SetParent(board, false);
                go.transform.localPosition = new Vector3(
                    (c - (cols - 1) / 2f) * SPACING,
                    BOARD_Y - (r - (rows - 1) / 2f) * SPACING, 0);
                PipeTile t = go.AddComponent<PipeTile>();
                t.Setup(kind, locked, rot, c, r);
                grid[c, r] = t;
            }
        }

        Scramble();
        ForEachTile(t => startRotations[t.x, t.y] = t.rotation);
        undo.Clear();
        moves = 0;

        FitCamera();
        orderText.text = "Order " + (index + 1) + " of " + LevelData.Levels.Length;
        customerText.text = level.customer;
        dialogueText.text = "“" + level.order + "”";

        titlePanel.SetActive(false);
        endPanel.SetActive(false);
        winPanel.SetActive(false);
        hud.SetActive(true);
        state = State.Playing;
        UpdateFlow(false);
    }

    static void ParseCode(char ch, out TileKind kind, out bool locked) {
        locked = char.IsUpper(ch) && ch != 'K' && ch != 'C';
        switch (char.ToLower(ch)) {
            case 'i': kind = TileKind.Straight; break;
            case 'l': kind = TileKind.Corner; break;
            case 't': kind = TileKind.Tee; break;
            case 'x': kind = TileKind.Cross; break;
            case 'k': kind = TileKind.Kettle; break;
            case 'c': kind = TileKind.Cup; break;
            default: kind = TileKind.Empty; break;
        }
    }

    // Randomly turns every movable pipe, making sure the puzzle doesn't start already solved
    void Scramble() {
        for (int attempt = 0; attempt < 50; attempt++) {
            ForEachTile(t => { if (t.CanRotate) t.SetRotation(Random.Range(0, 4), true); });
            if (!AllCupsFilled(ComputeWet())) return;
        }
    }

    // ---------------- Tea flow ----------------

    // Breadth-first search from the kettle through every connected pipe
    bool[,] ComputeWet() {
        bool[,] wet = new bool[cols, rows];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        ForEachTile(t => {
            if (t.kind == TileKind.Kettle) {
                wet[t.x, t.y] = true;
                queue.Enqueue(new Vector2Int(t.x, t.y));
            }
        });

        while (queue.Count > 0) {
            Vector2Int p = queue.Dequeue();
            int open = grid[p.x, p.y].Openings;
            for (int i = 0; i < 4; i++) {
                if ((open & DIRS[i]) == 0) continue;
                int nx = p.x + DX[i], ny = p.y + DY[i];
                if (nx < 0 || nx >= cols || ny < 0 || ny >= rows) continue;
                PipeTile n = grid[nx, ny];
                if (n == null || wet[nx, ny]) continue;
                int opposite = PipeTile.RotateMask(DIRS[i], 2);
                if ((n.Openings & opposite) == 0) continue;
                wet[nx, ny] = true;
                if (n.kind != TileKind.Cup) queue.Enqueue(new Vector2Int(nx, ny));
            }
        }
        return wet;
    }

    bool AllCupsFilled(bool[,] wet) {
        bool any = false;
        for (int r = 0; r < rows; r++) {
            for (int c = 0; c < cols; c++) {
                PipeTile t = grid[c, r];
                if (t != null && t.kind == TileKind.Cup) {
                    any = true;
                    if (!wet[c, r]) return false;
                }
            }
        }
        return any;
    }

    void UpdateFlow(bool playSounds) {
        bool[,] wet = ComputeWet();
        bool newCup = false;
        ForEachTile(t => {
            bool was = t.filled;
            t.SetFilled(wet[t.x, t.y]);
            if (t.kind == TileKind.Cup && t.filled && !was) newCup = true;
        });
        if (newCup && playSounds) audioSrc.PlayOneShot(SoundFX.Clink, 0.7f);
        movesText.text = "Turns: " + moves;

        if (state == State.Playing && AllCupsFilled(wet)) {
            state = State.Solved;
            Invoke(nameof(ShowWin), 0.5f);
        }
    }

    void ForEachTile(System.Action<PipeTile> action) {
        for (int r = 0; r < rows; r++) {
            for (int c = 0; c < cols; c++) {
                if (grid[c, r] != null) action(grid[c, r]);
            }
        }
    }

    // ---------------- Screens ----------------

    void ShowTitle() {
        state = State.Title;
        titlePanel.SetActive(true);
        hud.SetActive(false);
        winPanel.SetActive(false);
        endPanel.SetActive(false);
    }

    void StartGame() {
        LoadLevel(0);
    }

    void ShowWin() {
        audioSrc.PlayOneShot(SoundFX.Win, 0.6f);
        LevelInfo level = LevelData.Levels[levelIndex];
        winText.text = level.customer + ":\n“" + level.thanks + "”\n\nServed in " + moves + " turns.";
        bool last = levelIndex + 1 >= LevelData.Levels.Length;
        nextButtonLabel.text = last ? "Close up shop" : "Next customer";
        winPanel.SetActive(true);
    }

    void NextLevel() {
        if (levelIndex + 1 < LevelData.Levels.Length) {
            LoadLevel(levelIndex + 1);
        } else {
            ShowEnd();
        }
    }

    void ShowEnd() {
        state = State.Finished;
        if (board != null) Destroy(board.gameObject);
        grid = null;
        winPanel.SetActive(false);
        hud.SetActive(false);
        endPanel.SetActive(true);
    }

    void FitCamera() {
        float needHeight = rows * SPACING / 2f + 1.9f;
        float needWidth = (cols * SPACING / 2f + 0.8f) / cam.aspect;
        cam.orthographicSize = Mathf.Max(needHeight, needWidth, 3.2f);
    }

    // ---------------- UI ----------------

    void BuildUI() {
        if (FindObjectOfType<EventSystem>() == null) {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        GameObject canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGO.transform;

        // ----- In-game HUD -----
        hud = Stretch("HUD", root).gameObject;

        RectTransform top = Box("CustomerBox", hud.transform, new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(940, 132), PanelColor);
        orderText = Label(top, "Order", "", 20, TextAnchor.UpperLeft, FontStyle.Italic, new Vector2(0, 1), new Vector2(24, -12), new Vector2(400, 28));
        customerText = Label(top, "Customer", "", 28, TextAnchor.UpperLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(24, -40), new Vector2(890, 36));
        dialogueText = Label(top, "Dialogue", "", 24, TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1), new Vector2(24, -80), new Vector2(890, 46));

        MakeButton(hud.transform, "UndoButton", "Undo (Z)", new Vector2(0, 0), new Vector2(24, 20), new Vector2(170, 56), Undo);
        MakeButton(hud.transform, "ResetButton", "Reset (R)", new Vector2(0, 0), new Vector2(210, 20), new Vector2(170, 56), ResetLevel);
        movesText = Label(hud.transform, "Moves", "Turns: 0", 26, TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0), new Vector2(-24, 20), new Vector2(300, 56));
        Label(hud.transform, "Hint", "Left-click turns a pipe. Right-click turns it back. Riveted pipes can't turn.",
            17, TextAnchor.MiddleCenter, FontStyle.Italic, new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(520, 50));

        // ----- Order served popup -----
        winPanel = Stretch("WinPanel", root).gameObject;
        winPanel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
        RectTransform winBox = Box("WinBox", winPanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660, 360), PanelColor);
        Label(winBox, "WinTitle", "Order served!", 46, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0, 125), new Vector2(600, 70));
        winText = Label(winBox, "WinText", "", 24, TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(0, 15), new Vector2(600, 150));
        Button next = MakeButton(winBox, "NextButton", "Next customer", new Vector2(0.5f, 0.5f), new Vector2(0, -125), new Vector2(300, 64), NextLevel);
        nextButtonLabel = next.GetComponentInChildren<Text>();

        // ----- Title screen -----
        titlePanel = Stretch("TitlePanel", root).gameObject;
        titlePanel.AddComponent<Image>().color = Cream;
        Label(titlePanel.transform, "Title", "Kettle & Key", 96, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1000, 130));
        Label(titlePanel.transform, "Subtitle", "A cozy puzzle game about brewing tea for a rainy little town", 30, TextAnchor.MiddleCenter, FontStyle.Italic, new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(1100, 50));
        Label(titlePanel.transform, "Story", "Grandma's tea shop is yours now. Turn the pipes so tea flows from the kettle into every cup.\nNo timers, no way to lose. Just tea.",
            24, TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(0, -15), new Vector2(1000, 90));
        MakeButton(titlePanel.transform, "StartButton", "Open the shop", new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(320, 72), StartGame);
        Label(titlePanel.transform, "Credit", "Alpha build  |  CS382 Final Project  |  Cole Gruenke", 18, TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(800, 40));

        // ----- End screen -----
        endPanel = Stretch("EndPanel", root).gameObject;
        endPanel.AddComponent<Image>().color = Cream;
        Label(endPanel.transform, "EndTitle", "That's every order for today!", 56, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1100, 90));
        Label(endPanel.transform, "EndText", "Thanks for playing the Kettle & Key alpha.\nMore customers, valves, and milk blends are coming in the full version.",
            26, TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1000, 100));
        MakeButton(endPanel.transform, "PlayAgainButton", "Play again", new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(300, 68), StartGame);
    }

    RectTransform Stretch(string name, Transform parent) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    RectTransform Place(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color) {
        RectTransform rt = Place(name, parent, anchor, pos, size);
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    Text Label(Transform parent, string name, string text, int size, TextAnchor align, FontStyle style,
               Vector2 anchor, Vector2 pos, Vector2 boxSize) {
        RectTransform rt = Place(name, parent, anchor, pos, boxSize);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = Ink;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick) {
        RectTransform rt = Place(name, parent, anchor, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = ButtonColor;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(onClick);

        Text t = Label(rt, "Label", label, 26, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        t.color = Color.white;
        return b;
    }
}
